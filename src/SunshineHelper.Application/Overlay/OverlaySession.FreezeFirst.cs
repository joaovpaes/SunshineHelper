using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using SunshineHelper.Domain.Features;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// Q2b (docs/adr/0029): with the switch <c>overlay.freezeFirst</c> on, the game is frozen before
/// the overlay is shown, and the opening waits for it up to 300 ms (freezing directly) or 1.5 s
/// (through the administrator task). Past the limit, or when the pause fails, the overlay opens
/// anyway with a warning; a pause that ends later still holds, and closing the overlay lets the
/// game run again (the pause service runs one operation at a time, so the order is kept).
/// </summary>
public sealed partial class OverlaySession
{
    private static readonly TimeSpan _freezeLimit = TimeSpan.FromMilliseconds(300);
    private static readonly TimeSpan _freezeLimitThroughTask = TimeSpan.FromMilliseconds(1500);

    private static readonly TimeSpan[] _focusChecks = [TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(300)];

    private string? _timeoutNote;

    /// <summary>The steps of the opening under way (D-OVERLAY-PRIMEIRA-ABERTURA).</summary>
    private StepTimes? _steps;

    /// <summary>What the opening learned while it waited for the pause.</summary>
    /// <param name="Report">The pause part of the open report line; ends when the pause does.</param>
    /// <param name="Freeze">The <c>freeze-ms=</c> and <c>freeze-before-show=</c> part of the line.</param>
    /// <param name="Pause">The pause itself, which may still be running.</param>
    /// <param name="Frozen">The game was frozen within the limit, before the window shows.</param>
    private sealed record EarlyFreeze(Task<string> Report, string Freeze, Task<PauseOutcome?> Pause, bool Frozen = false);

    private bool CoverGameOn => new FeatureFlags(_host.Settings).IsEnabled(FeatureCatalog.CoverGameKey);

    /// <summary>PV2 (D-OVERLAY-PAUSA-QUADROS, <c>overlay.coverGame</c>): the picture of the frozen game the window shows
    /// under its veil, so with FreeSync the screen no longer follows the stopped game. Only when the game was frozen
    /// before the window shows; null otherwise, or when Windows refused, and the window is the one of today.</summary>
    private ScreenPicture? CoverFor(EarlyFreeze? early)
    {
        if (early is not { Frozen: true } || !CoverGameOn)
        {
            return null;
        }

        ScreenPicture? picture = TakePicture();
        _steps?.Mark("picture");
        return picture;
    }

    /// <summary>Takes the picture and tells its size (D-OVERLAY-FOTO-ZOOM), or that Windows refused it.</summary>
    private ScreenPicture? TakePicture()
    {
        ScreenPicture? picture = _desktop.TakeScreenPicture();
        if (picture is null)
        {
            _host.Log(DiagnosticLevel.Warning, "overlay", "could not take the picture of the frozen game: the overlay shows the game behind it as before");
        }
        else
        {
            _host.Log(DiagnosticLevel.Info, "overlay", "picture of the frozen game: " + picture.Describe());
        }

        return picture;
    }

    /// <summary>The same picture for the window opened unseen before the game froze (one run of the administrator task):
    /// taken once the run answered that the game is frozen, right before the window comes in.</summary>
    private void CoverLate(IOverlaySurface window)
    {
        if (!CoverGameOn)
        {
            return;
        }

        if (TakePicture() is { } picture && !window.CoverWith(picture))
        {
            _host.Log(DiagnosticLevel.Info, "overlay", "the picture of the frozen game needs the window mixed by Windows (overlay.smoothWindow): the overlay shows the game behind it as before");
        }
    }

    /// <summary>The window is on screen with nothing to see (one run of the task is still going).</summary>
    private bool _hidden;

    /// <summary>The pause that also brings the overlay forward, asked before the window exists.</summary>
    private sealed record OneRun(Task<PauseOutcome?> Pause, Task<string> Report, TimeSpan Started);

    private bool FreezeFirstOn => new FeatureFlags(_host.Settings).IsEnabled(FeatureCatalog.FreezeFirstKey);

    /// <summary>True when the key that lets the app take the front goes out before the game is frozen
    /// (D-OVERLAY-PRIMEIRA-ABERTURA). Over an administrator game the task asks for the front instead.</summary>
    private bool UnlocksBeforeFreeze(ForegroundWindow pauseTarget) =>
        _takeFocus
        && new FeatureFlags(_host.Settings).IsEnabled(FeatureCatalog.UnlockBeforeFreezeKey)
        && !OverlayFrontService.NeedsTask(_host.OverlayFront.Classify(pauseTarget));

    /// <summary>This app's process when the freeze and the front go in one run of the administrator task: the
    /// switch is on, the overlay takes the focus and the game in front runs as administrator. Null otherwise.</summary>
    private ProcessIdentity? AppForOneRun(ForegroundWindow pauseTarget) =>
        _takeFocus
        && new FeatureFlags(_host.Settings).IsEnabled(FeatureCatalog.FreezeAndFrontKey)
        && OverlayFrontService.NeedsTask(_host.OverlayFront.Classify(pauseTarget))
            ? _host.OverlayFront.Self()
            : null;

    /// <summary>The run starts first and the window opens right behind it, unseen: the task waits for that window
    /// after it froze the game (section 8 of docs/adr/0017-fechar-jogo-de-administrador.md).</summary>
    private void OpenWithOneRun(TimeSpan openStarted, ForegroundWindow pauseTarget, int frontBefore, ProcessIdentity app)
    {
        TimeSpan started = _clock.Elapsed;
        var report = new TaskCompletionSource<string>();
        Task<PauseOutcome?> pause = _freeze.PauseAsync(pauseTarget, report, app);
        Show(openStarted, holding: false, pauseTarget, frontBefore, early: null, new OneRun(pause, report.Task, started));
    }

    /// <summary>Brings the window in when the run answered, or after 1.5 s whatever happened; then asks the task for
    /// the front on its own when that run did not get it.</summary>
    private async Task RevealAfterOneRunAsync(IOverlaySurface window, ForegroundWindow pauseTarget, string before, TimeSpan openStarted, int openMs, OneRun run)
    {
        bool done = false;
        PauseOutcome? outcome = null;
        try
        {
            done = await Task.WhenAny(run.Pause, _clock.Delay(_freezeLimitThroughTask)) == run.Pause;
            outcome = done ? await run.Pause : null;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _host.Log(DiagnosticLevel.Warning, "overlay", "could not wait for the pause: " + ex.Message);
        }

        // Closed meanwhile: closing already lets the game run again.
        if (!ReferenceEquals(_window, window))
        {
            return;
        }

        string token = !done ? "timeout" : Token(outcome);
        NoteFailedPause(token, outcome);
        if (token == "yes")
        {
            CoverLate(window);
        }

        _hidden = false;
        window.Reveal();

        var culture = System.Globalization.CultureInfo.InvariantCulture;
        string freeze = "freeze-ms=" + ((int)(_clock.Elapsed - run.Started).TotalMilliseconds).ToString(culture)
            + "; freeze-before-show=" + token
            + "; reveal-ms=" + ((int)(_clock.Elapsed - openStarted).TotalMilliseconds).ToString(culture);
        LogOpenReportAsync(window, outcome?.FrontTaken == true ? "taken-with-freeze" : "asked-with-freeze", before, run.Report, openMs, freeze).Observe(_fireLog, "overlay", "log open report");

        await AfterFreezeFirstAsync(new EarlyFreeze(run.Report, freeze, run.Pause));
        if (!done)
        {
            outcome = await run.Pause;
        }

        if (!ReferenceEquals(_window, window))
        {
            return;
        }

        if (outcome?.FrontTaken != true)
        {
            await TakeFrontThroughTaskAsync(_host.OverlayFront.Classify(pauseTarget), "when it opened");
        }

        await ConfirmFocusAsync(window);
    }

    private void NoteFailedPause(string token, PauseOutcome? outcome)
    {
        if (token is "timeout" or "failed")
        {
            _timeoutNote = Text(token == "timeout" ? "Overlay.Note.NotPausedSlow" : outcome?.Result == PauseResult.Elevated ? "Overlay.Note.NotPausedElevated" : "Overlay.Note.NotPausedFailed");
        }
    }

    /// <summary>Asks for the pause, waits for it within the limit, then shows the window (or, when the
    /// overlay was closed meanwhile, lets the game run again and shows nothing).</summary>
    private async Task FreezeThenShowAsync(TimeSpan openStarted, ForegroundWindow pauseTarget, int frontBefore)
    {
        try
        {
            TimeSpan freezeStarted = _clock.Elapsed;
            var report = new TaskCompletionSource<string>();
            Task<PauseOutcome?> pause = _freeze.PauseAsync(pauseTarget, report);
            Task cancelled = _openCancelled!.Task;

            bool done = await WaitForPauseAsync(pause, cancelled);
            int freezeMs = (int)(_clock.Elapsed - freezeStarted).TotalMilliseconds;

            if (cancelled.IsCompleted)
            {
                _opening = false;
                await _freeze.ResumeOnCloseAsync();
                _host.Log(DiagnosticLevel.Info, "overlay", "closed before it was shown");
                return;
            }

            PauseOutcome? outcome = done ? await pause : null;
            string token = !done ? "timeout" : Token(outcome);
            string freeze = "freeze-ms=" + freezeMs.ToString(System.Globalization.CultureInfo.InvariantCulture) + "; freeze-before-show=" + token;
            NoteFailedPause(token, outcome);
            _opening = false;
            Show(openStarted, holding: false, pauseTarget, frontBefore, new EarlyFreeze(report.Task, freeze, pause, Frozen: token == "yes"));
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _opening = false;
            _host.Log(DiagnosticLevel.Warning, "overlay", "could not open after the pause: " + ex.Message);
            if (_window is null)
            {
                await _freeze.ResumeOnCloseAsync();
            }
        }
    }

    /// <summary>True when the pause ended within the limit. A request that goes through the
    /// administrator task gets 1.5 s in all; the service says when it does.</summary>
    private async Task<bool> WaitForPauseAsync(Task pause, Task cancelled)
    {
        Task first = await Task.WhenAny(pause, cancelled, _clock.Delay(_freezeLimit));
        if (first == pause || first == cancelled)
        {
            return first == pause;
        }

        if (!_host.Pause.PausingThroughTask)
        {
            return false;
        }

        Task second = await Task.WhenAny(pause, cancelled, _clock.Delay(_freezeLimitThroughTask - _freezeLimit));
        return second == pause;
    }

    private static string Token(PauseOutcome? outcome) => outcome?.Result switch
    {
        PauseResult.Paused => "yes",
        null or PauseResult.Failed or PauseResult.NotSaved or PauseResult.Elevated or PauseResult.Gone or PauseResult.PreviousStillPaused => "failed",
        _ => "skipped",
    };

    /// <summary>After the window is on screen: the note of a pause that failed or took too long, and,
    /// when the pause ends later and holds, the note goes away.</summary>
    private async Task AfterFreezeFirstAsync(EarlyFreeze early)
    {
        if (_timeoutNote is { } note)
        {
            _note = note;
            _noteKind = OverlayNoteKind.Warn;
            Render();
        }

        if (early.Pause.IsCompleted)
        {
            return;
        }

        PauseOutcome? outcome = await early.Pause;
        if (outcome?.Result == PauseResult.Paused && _window is not null)
        {
            if (_note is not null && _note == _timeoutNote)
            {
                _note = null;
                _noteKind = OverlayNoteKind.None;
            }

            Render();
        }
    }

    /// <summary>Q3a (docs/adr/0030): Windows may let another program (Playnite in full screen reads
    /// the controller too) take the front a moment after the overlay opened. Looks at 100 and 300 ms
    /// and asks for the front back when it is gone; one log line says how each look went.</summary>
    private async Task ConfirmFocusAsync(IOverlaySurface window)
    {
        try
        {
            var results = new List<string>(2);
            TimeSpan done = TimeSpan.Zero;
            foreach (TimeSpan at in _focusChecks)
            {
                await _clock.Delay(at - done);
                done = at;
                if (!ReferenceEquals(_window, window))
                {
                    return;
                }

                string ms = ((int)at.TotalMilliseconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
                results.Add(ms + " ms=" + await TakeFrontBackAsync("at " + ms + " ms"));
            }

            _host.Log(DiagnosticLevel.Info, "focus", "focus-confirm: " + string.Join("; ", results));
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _host.Log(DiagnosticLevel.Warning, "focus", "could not confirm the focus: " + ex.Message);
        }
    }
}

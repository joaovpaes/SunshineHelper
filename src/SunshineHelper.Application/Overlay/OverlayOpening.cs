using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Pause;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// The opening of the overlay (ROADMAP REF2c), from the window in front to the window on screen, and the line of the
/// log that tells how it went. It moved out of <see cref="OverlaySession"/> without changing what it does; the order
/// of the calls and the log lines are the same. Everything here runs on the overlay's thread.
///
/// Q2b (docs/adr/0029): the game is frozen before
/// the overlay is shown, and the opening waits for it up to 300 ms (freezing directly) or 1.5 s
/// (through the administrator task). Past the limit, or when the pause fails, the overlay opens
/// anyway with a warning; a pause that ends later still holds, and closing the overlay lets the
/// game run again (the pause service runs one operation at a time, so the order is kept).
/// </summary>
internal sealed class OverlayOpening
{
    private static readonly TimeSpan _freezeLimit = TimeSpan.FromMilliseconds(300);
    private static readonly TimeSpan _freezeLimitThroughTask = TimeSpan.FromMilliseconds(1500);

    private readonly IOverlayServices _host;
    private readonly IOverlayDesktop _desktop;
    private readonly IOverlayClock _clock;
    private readonly OverlayHostLog _log;
    private readonly OverlayPresenter _screen;
    private readonly OverlayFocus _focus;
    private readonly OverlayFreeze _freeze;
    private readonly OverlayInputGate _input;
    private readonly OverlayWarmUp _warmUp;
    private readonly Action _startTicking;
    private readonly Action _noteScreen;

    private bool _opening;
    private TaskCompletionSource? _openCancelled;
    private string? _timeoutNote;

    /// <summary>The steps of the opening under way (D-OVERLAY-PRIMEIRA-ABERTURA).</summary>
    private StepTimes? _steps;

    /// <summary>The window is on screen with nothing to see (one run of the task is still going).</summary>
    private bool _hidden;

    /// <param name="host">The app's services.</param>
    /// <param name="desktop">Windows: the window in front, the picture of the game and the overlay's own window.</param>
    /// <param name="clock">The time.</param>
    /// <param name="log">Where an error nobody waits for goes.</param>
    /// <param name="screen">What the overlay shows.</param>
    /// <param name="focus">Who is in front.</param>
    /// <param name="freeze">The pause of the game.</param>
    /// <param name="input">The controller, read from the moment the window is on screen.</param>
    /// <param name="warmUp">Told that a window was made: nothing left to prepare.</param>
    /// <param name="startTicking">Starts the frames of the overlay.</param>
    /// <param name="noteScreen">Called wherever <see cref="Waiting"/> changes or the window shows (ADR 0069).</param>
    public OverlayOpening(
        IOverlayServices host,
        IOverlayDesktop desktop,
        IOverlayClock clock,
        OverlayHostLog log,
        OverlayPresenter screen,
        OverlayFocus focus,
        OverlayFreeze freeze,
        OverlayInputGate input,
        OverlayWarmUp warmUp,
        Action startTicking,
        Action noteScreen)
    {
        _host = host;
        _desktop = desktop;
        _clock = clock;
        _log = log;
        _screen = screen;
        _focus = focus;
        _freeze = freeze;
        _input = input;
        _warmUp = warmUp;
        _startTicking = startTicking;
        _noteScreen = noteScreen;
    }

    /// <summary>The game is being frozen and there is no window yet.</summary>
    public bool Waiting => _opening;

    /// <summary>The window is there with nothing to see yet: a button pressed now is not a choice.</summary>
    public bool Hidden => _hidden;

    /// <summary>A new opening; the time of each step counts from here.</summary>
    public void Begin()
    {
        _steps = new StepTimes(() => _clock.Elapsed);
        _timeoutNote = null;
        _hidden = false;
    }

    /// <summary>Closed while <see cref="Waiting"/>: the opening ends without a window.</summary>
    public void Cancel() => _openCancelled?.TrySetResult();

    /// <summary>What the opening learned while it waited for the pause.</summary>
    /// <param name="Report">The pause part of the open report line; ends when the pause does.</param>
    /// <param name="Freeze">The <c>freeze-ms=</c> and <c>freeze-before-show=</c> part of the line.</param>
    /// <param name="Pause">The pause itself, which may still be running.</param>
    /// <param name="Frozen">The game was frozen within the limit, before the window shows.</param>
    private sealed record EarlyFreeze(Task<string> Report, string Freeze, Task<PauseOutcome?> Pause, bool Frozen = false);

    /// <summary>Reads what is in front and opens: with the game frozen first, in one run of the administrator task, or
    /// at once over a game that was already frozen.</summary>
    public void Start(TimeSpan openStarted)
    {
        // Read before the overlay is on screen: after that, the overlay is the window in front.
        // A game kept paused while another window is in front (A on the Windows screen) is
        // already frozen: the overlay does not pause the window in front now on top of it.
        _freeze.BeginOpen();
        // D-OVERLAY-ADMIN-SEM-PAUSA: the game in front is read also without the pause, when the overlay
        // takes the focus: over a program that runs as administrator the app's own request only fails
        // (~400 ms), so the task must be asked at once. Everything that pauses is still guarded by _freeze.Requested.
        ForegroundWindow pauseTarget = _freeze.Requested || _focus.Wanted ? _host.GetGameForeground() : ForegroundWindow.Nothing;

        int frontBefore = _desktop.GetForegroundProcessId();
        _focus.RememberFront();
        _steps?.Mark("prepare");

        if (_freeze.Requested)
        {
            if (_focus.AppForOneRun(pauseTarget) is { } app)
            {
                OpenWithOneRun(openStarted, pauseTarget, frontBefore, app);
                return;
            }

            if (_focus.UnlocksBeforeFreeze(pauseTarget))
            {
                _desktop.UnlockFocus();
                _steps?.Mark("unlock");
            }

            _opening = true;
            _noteScreen();
            _openCancelled = new TaskCompletionSource();
            FreezeThenShowAsync(openStarted, pauseTarget, frontBefore).Observe(_log, "overlay", "freeze then show");
            return;
        }

        Show(openStarted, pauseTarget, frontBefore, early: null);
    }

    /// <summary>Puts the window on screen and starts what follows. <paramref name="early"/> is set
    /// when the game was frozen before this (<see cref="FreezeThenShowAsync"/>); null when a game kept
    /// paused behind another window was already frozen.</summary>
    private void Show(TimeSpan openStarted, ForegroundWindow pauseTarget, int frontBefore, EarlyFreeze? early, OneRun? oneRun = null)
    {
        if (early is not null)
        {
            _steps?.Mark("freeze");
        }

        // D-OVERLAY-ABRIR-ADMIN: which program is in front right after the game was frozen.
        int frontAtShow = early is not null ? _desktop.GetForegroundProcessId() : frontBefore;
        IOverlaySurface window = _desktop.CreateSurface(_host.GameNames.Display, CoverFor(early));
        _screen.Attach(window);
        _noteScreen();
        _warmUp.WindowMade();
        _steps?.Mark("create");
        _hidden = oneRun is not null;
        if (_hidden)
        {
            window.OpenHidden();
        }
        else
        {
            window.Open(_focus.Wanted);
        }

        _steps?.Mark("show");
        Task<(string Focus, ForegroundWindow? ElevatedFront)>? front = null;
        if (_focus.Wanted && oneRun is null)
        {
            front = _focus.TakeAtShowAsync(window, pauseTarget, frontAtShow);
            _steps?.Mark("focus");
        }

        _input.Start();
        _host.Log(DiagnosticLevel.Info, "overlay", "opened");
        _focus.QuietPlayniteAtOpening();
        _screen.Render();
        _startTicking();
        int openMs = (int)(_clock.Elapsed - openStarted).TotalMilliseconds;
        if (_steps is { } steps)
        {
            steps.Mark("draw");
            _host.Log(DiagnosticLevel.Info, "overlay", DiagnosticEvents.OverlayOpenSteps, steps.Describe("open steps"));
        }

        if (oneRun is not null)
        {
            RevealAfterOneRunAsync(window, pauseTarget, _desktop.ProgramName(frontBefore), openStarted, openMs, oneRun).Observe(_log, "overlay", "reveal after one run");
            return;
        }

        FollowAsync(window, front, _desktop.ProgramName(frontBefore), early, openMs).Observe(_log, "overlay", "follow the opening");
    }

    /// <summary>What follows the window on screen. The note of a pause that failed comes at once. The looks that confirm the
    /// focus and the line of this opening come when Windows answered about the front, which may be a moment after the
    /// request; the window is already drawn and hears the controller by then (REF4).</summary>
    private async Task FollowAsync(
        IOverlaySurface window, Task<(string Focus, ForegroundWindow? ElevatedFront)>? front, string before, EarlyFreeze? early, int openMs)
    {
        // Not after the answer: by then an action may have said something, and this note would cover it (REF7).
        if (early is not null)
        {
            AfterFreezeFirstAsync(early).Observe(_log, "overlay", "after freeze first");
        }

        (string focus, ForegroundWindow? elevatedFront) = front is null ? ("off", null) : await front;
        if (front is not null)
        {
            _focus.ConfirmAsync(window).Observe(_log, "overlay", "confirm focus");
        }

        LogOpenReportAsync(window, focus, before, early?.Report ?? Task.FromResult("kept-from-before"), openMs, early?.Freeze).Observe(_log, "overlay", "log open report");
        if (elevatedFront is not null)
        {
            await _focus.ThroughTaskAsync(elevatedFront, "when it opened");
        }
    }

    /// <summary>Writes the line of this opening (<see cref="OverlayOpenReport"/>).</summary>
    private async Task LogOpenReportAsync(IOverlaySurface window, string focus, string before, Task<string> pause, int openMs, string? freeze = null)
    {
        try
        {
            nint overlay = window.Handle;
            string line = await OverlayOpenReport.BuildAsync(
                focus,
                before,
                () => new FrontSample(
                    _desktop.ProgramName(_desktop.GetForegroundProcessId()),
                    _desktop.GetForeground() == overlay,
                    !ReferenceEquals(_screen.Window, window)),
                _clock.Delay,
                pause,
                openMs,
                freeze);
            _host.Log(DiagnosticLevel.Info, "overlay", DiagnosticEvents.OverlayOpenReport, line);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _host.Log(DiagnosticLevel.Warning, "overlay", "could not write the open report: " + ex.Message);
        }
    }

    /// <summary>PV2 (D-OVERLAY-PAUSA-QUADROS): the picture of the frozen game the window shows under its veil, so with
    /// FreeSync the screen no longer follows the stopped game. Only when the game was frozen before the window shows;
    /// null otherwise, or when Windows refused, and the window shows the game behind it.</summary>
    private ScreenPicture? CoverFor(EarlyFreeze? early)
    {
        if (early is not { Frozen: true })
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
        if (TakePicture() is { } picture && !window.CoverWith(picture))
        {
            _host.Log(DiagnosticLevel.Info, "overlay", "the picture of the frozen game needs the window mixed by Windows: the overlay shows the game behind it as before");
        }
    }

    /// <summary>The pause that also brings the overlay forward, asked before the window exists.</summary>
    private sealed record OneRun(Task<PauseOutcome?> Pause, Task<string> Report, TimeSpan Started);

    /// <summary>The run starts first and the window opens right behind it, unseen: the task waits for that window
    /// after it froze the game (section 8 of docs/adr/0017-fechar-jogo-de-administrador.md).</summary>
    private void OpenWithOneRun(TimeSpan openStarted, ForegroundWindow pauseTarget, int frontBefore, ProcessIdentity app)
    {
        TimeSpan started = _clock.Elapsed;
        var report = new TaskCompletionSource<string>();
        Task<PauseOutcome?> pause = _freeze.PauseAsync(pauseTarget, report, app);
        Show(openStarted, pauseTarget, frontBefore, early: null, new OneRun(pause, report.Task, started));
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
        if (!ReferenceEquals(_screen.Window, window))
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
        LogOpenReportAsync(window, outcome?.FrontTaken == true ? "taken-with-freeze" : "asked-with-freeze", before, run.Report, openMs, freeze).Observe(_log, "overlay", "log open report");

        await AfterFreezeFirstAsync(new EarlyFreeze(run.Report, freeze, run.Pause));
        if (!done)
        {
            outcome = await run.Pause;
        }

        if (!ReferenceEquals(_screen.Window, window))
        {
            return;
        }

        if (outcome?.FrontTaken != true)
        {
            await _focus.ThroughTaskAsync(_host.OverlayFront.Classify(pauseTarget), "when it opened");
        }

        await _focus.ConfirmAsync(window);
    }

    private void NoteFailedPause(string token, PauseOutcome? outcome)
    {
        if (token is "timeout" or "failed")
        {
            _timeoutNote = _screen.Text(token == "timeout" ? "Overlay.Note.NotPausedSlow" : outcome?.Result == PauseResult.Elevated ? "Overlay.Note.NotPausedElevated" : "Overlay.Note.NotPausedFailed");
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
                _noteScreen();
                await _freeze.ResumeOnCloseAsync();
                _host.Log(DiagnosticLevel.Info, "overlay", "closed before it was shown");
                return;
            }

            PauseOutcome? outcome = done ? await pause : null;
            string token = !done ? "timeout" : Token(outcome);
            string freeze = "freeze-ms=" + freezeMs.ToString(System.Globalization.CultureInfo.InvariantCulture) + "; freeze-before-show=" + token;
            NoteFailedPause(token, outcome);
            _opening = false;
            Show(openStarted, pauseTarget, frontBefore, new EarlyFreeze(report.Task, freeze, pause, Frozen: token == "yes"));
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _opening = false;
            _noteScreen();
            _host.Log(DiagnosticLevel.Warning, "overlay", "could not open after the pause: " + ex.Message);
            if (_screen.Window is null)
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
            _screen.SayText(OverlayNoteKind.Warn, note);
            _screen.Render();
        }

        if (early.Pause.IsCompleted)
        {
            return;
        }

        PauseOutcome? outcome = await early.Pause;
        if (outcome?.Result == PauseResult.Paused && _screen.Window is not null)
        {
            if (_screen.Note is not null && _screen.Note == _timeoutNote)
            {
                _screen.ClearNote();
            }

            _screen.Render();
        }
    }
}

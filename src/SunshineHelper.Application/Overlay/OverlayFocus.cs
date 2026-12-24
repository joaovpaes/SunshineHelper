using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// Who is in front while the overlay is open (ROADMAP REF2b): asks Windows for the front, or the administrator
/// task when the game in front runs as administrator, asks again when another program takes it, remembers who had
/// it before, logs who passed in front, and keeps Playnite, behind the overlay, from taking the controller. It moved out
/// of <see cref="OverlaySession"/> without changing what it does; the order of the calls and the log lines are the
/// same. Everything here runs on the overlay's thread.
/// </summary>
internal sealed class OverlayFocus
{
    private static readonly TimeSpan _frontTraceLength = TimeSpan.FromSeconds(6);
    private static readonly TimeSpan _frontTraceStep = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan _playniteQuietInterval = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan[] _focusChecks = [TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(300)];

    private readonly IOverlayServices _host;
    private readonly IOverlayDesktop _desktop;
    private readonly IOverlayClock _clock;
    private readonly OverlayPresenter _screen;
    private readonly OverlayHostLog _log;
    private nint _previousForeground;
    private bool _takeFocus;
    private TimeSpan _nextPlayniteQuiet;

    public OverlayFocus(IOverlayServices host, IOverlayDesktop desktop, IOverlayClock clock, OverlayPresenter screen, OverlayHostLog log)
    {
        _host = host;
        _desktop = desktop;
        _clock = clock;
        _screen = screen;
        _log = log;
    }

    /// <summary>The person lets the overlay take the focus (the setting, read when it opens).</summary>
    public bool Wanted => _takeFocus;

    /// <summary>Windows is switching to the window the person chose, and the overlay goes on drawing meanwhile (REF4). Nothing
    /// here works against the choice: the front is not asked back, and Playnite, maybe the one chosen, is not told it is
    /// not active.</summary>
    public bool GivingFront { get; set; }

    /// <summary>A new opening.</summary>
    public void Begin(bool takeFocus)
    {
        _takeFocus = takeFocus;
        _nextPlayniteQuiet = TimeSpan.Zero;
        GivingFront = false;
    }

    /// <summary>Notes the window in front, before the overlay is on screen, to give it the focus back at the end.</summary>
    public void RememberFront() => _previousForeground = _takeFocus ? _desktop.GetForeground() : 0;

    /// <summary>The overlay leaves another window in front: nobody gets the focus back.</summary>
    public void ForgetPrevious() => _previousForeground = 0;

    /// <summary>The window that gets the focus back, once; 0 when there is none.</summary>
    public nint TakePrevious()
    {
        nint previous = _previousForeground;
        _previousForeground = 0;
        return previous;
    }

    /// <summary>True when the key that lets the app take the front goes out before the game is frozen
    /// (D-OVERLAY-PRIMEIRA-ABERTURA). Over an administrator game the task asks for the front instead.</summary>
    public bool UnlocksBeforeFreeze(ForegroundWindow pauseTarget) =>
        _takeFocus
        && !OverlayFrontService.NeedsTask(_host.OverlayFront.Classify(pauseTarget));

    /// <summary>This app's process when the freeze and the front go in one run of the administrator task: the
    /// overlay takes the focus and the game in front runs as administrator. Null otherwise.</summary>
    public ProcessIdentity? AppForOneRun(ForegroundWindow pauseTarget) =>
        _takeFocus
        && OverlayFrontService.NeedsTask(_host.OverlayFront.Classify(pauseTarget))
            ? _host.OverlayFront.Self()
            : null;

    /// <summary>Asks for the front for the window that just opened: at once, and the answer may come a moment later (REF4).
    /// Returns the word of the open report, and the program in front when only the administrator task can take the
    /// front from it.</summary>
    public async Task<(string Focus, ForegroundWindow? ElevatedFront)> TakeAtShowAsync(IOverlaySurface window, ForegroundWindow pauseTarget, int frontAtShow)
    {
        // Over a program that runs as administrator every request of the app fails, after ~400 ms
        // of tries (D-OVERLAY-ABRIR-ADMIN): ask the task at once instead. The game was read
        // before the window opened (pauseTarget); it is still the one in front.
        bool overAdministrator = OverlayFrontService.NeedsTask(_host.OverlayFront.Classify(pauseTarget));
        var outcome = overAdministrator && _desktop.GetForeground() != window.Handle
            ? FocusOutcome.Refused
            : await _desktop.RequestFocusAsync(window.Handle);
        if (!ReferenceEquals(_screen.Window, window))
        {
            // Closed before Windows answered: who is in front says nothing about the overlay any more.
            return ("closed", null);
        }

        string focus = Token(outcome);
        ForegroundWindow? elevatedFront = null;
        if (outcome == FocusOutcome.Refused)
        {
            ForegroundWindow front = _host.OverlayFront.Classify(_host.GetGameForeground());
            if (OverlayFrontService.NeedsTask(front))
            {
                // Windows blocks every request of the app over a program that runs as
                // administrator; the administrator task may do it (ADR 0017, section 7).
                elevatedFront = front;
                focus = "refused-asked-task";
                _host.Log(DiagnosticLevel.Info, "overlay", "opened without the focus: the program in front runs as administrator; asking the administrator task for the front");
            }
            else
            {
                // Not an error: the overlay works either way, and the game may also get the buttons.
                _host.Log(DiagnosticLevel.Info, "overlay", "opened without the focus: Windows kept the game in front, so the controller buttons may also reach the game");
            }

            // D-OVERLAY-ABRIR-ADMIN: who held the front while the focus was refused, and who takes it next.
            _host.Log(DiagnosticLevel.Info, "focus", "focus refused: in front before the window: '" + _desktop.ProgramName(frontAtShow) + "'; after the refusal: '" + _desktop.ProgramName(_desktop.GetForegroundProcessId()) + "'");
            TraceAsync("after the focus was refused").Observe(_log, "overlay", "trace front");
        }
        else
        {
            _host.Log(DiagnosticLevel.Info, "overlay", "took the focus (" + Describe(outcome) + "); a game that reads the controller in the background may still get the buttons");
        }

        return (focus, elevatedFront);
    }

    /// <summary>Asks the administrator task to bring the overlay over <paramref name="front"/>. Does
    /// nothing when the overlay closed meanwhile or the person chose another window; the service logs how it went.</summary>
    public async Task ThroughTaskAsync(ForegroundWindow front, string moment)
    {
        if (_screen.Window is null || GivingFront)
        {
            return;
        }

        try
        {
            _ = await _host.OverlayFront.BringForwardAsync(front, moment, CancellationToken.None);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _host.Log(DiagnosticLevel.Warning, "overlay", "could not ask the administrator task for the front: " + ex.Message);
        }
    }

    /// <summary>Q3a (docs/adr/0030): Windows may let another program (Playnite in full screen reads
    /// the controller too) take the front a moment after the overlay opened. Looks at 100 and 300 ms
    /// and asks for the front back when it is gone; one log line says how each look went.</summary>
    public async Task ConfirmAsync(IOverlaySurface window)
    {
        try
        {
            var results = new List<string>(2);
            TimeSpan done = TimeSpan.Zero;
            foreach (TimeSpan at in _focusChecks)
            {
                await _clock.Delay(at - done);
                done = at;
                if (!ReferenceEquals(_screen.Window, window))
                {
                    return;
                }

                string ms = ((int)at.TotalMilliseconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
                results.Add(ms + " ms=" + await TakeBackAsync("at " + ms + " ms"));
            }

            _host.Log(DiagnosticLevel.Info, "focus", "focus-confirm: " + string.Join("; ", results));
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _host.Log(DiagnosticLevel.Warning, "focus", "could not confirm the focus: " + ex.Message);
        }
    }

    /// <summary>Asks for the front again for the open overlay when another program took it.
    /// Says how it went: <c>ok</c> (nothing to do), <c>retaken</c>, <c>refused</c>, <c>closed</c>, <c>off</c>.</summary>
    private async Task<string> TakeBackAsync(string when)
    {
        while (GivingFront)
        {
            // Asking now would take the front from the window the person chose: looks when Windows answered.
            await _clock.Delay(_frontTraceStep);
        }

        if (_screen.Window is not { } window || !_takeFocus)
        {
            return "off";
        }

        if (_desktop.GetForeground() == window.Handle)
        {
            return "ok";
        }

        // Over an administrator game the app's own request always fails, after ~0.3 s of tries
        // (D-OVERLAY-TRAVADA-ABERTURA): as at the opening, go straight to the task.
        ForegroundWindow front = _host.OverlayFront.Classify(_host.GetGameForeground());
        bool overAdministrator = OverlayFrontService.NeedsTask(front);
        var outcome = overAdministrator ? FocusOutcome.Refused : await _desktop.RequestFocusAsync(window.Handle);
        if (!ReferenceEquals(_screen.Window, window))
        {
            return "closed";
        }

        if (outcome != FocusOutcome.Refused)
        {
            _host.Log(DiagnosticLevel.Info, "overlay", "took the front back " + when + " (" + Describe(outcome) + ")");
            return "retaken";
        }

        if (overAdministrator)
        {
            await ThroughTaskAsync(front, when);
        }
        else
        {
            _host.Log(DiagnosticLevel.Info, "overlay", "Windows did not give the front back to the overlay " + when);
        }

        return "refused";
    }

    /// <summary>
    /// After a change of HDR or resolution from the overlay. Windows tells every program that the
    /// screen changed, and a launcher may come to the front then (seen with Playnite after an HDR
    /// change, 2026-11-30): 1 s after, if the overlay took the focus when it opened and is no
    /// longer in front, it asks for the front again (through the administrator task when the
    /// program in front runs as administrator), so closing it still gives the front back to the
    /// game. Also logs which program is in front before, 1 s and 3 s after. Program names only,
    /// never window titles.
    /// </summary>
    public async Task FollowChangeAsync(int frontBefore)
    {
        try
        {
            string before = _desktop.ProgramName(frontBefore);
            await _clock.Delay(TimeSpan.FromSeconds(1));
            string oneSecond = _desktop.ProgramName(_desktop.GetForegroundProcessId());
            await TakeBackAsync("after the change");
            QuietPlaynite("1 s after the change");
            await _clock.Delay(TimeSpan.FromSeconds(2));
            string threeSeconds = _desktop.ProgramName(_desktop.GetForegroundProcessId());
            QuietPlaynite("3 s after the change");
            _host.Log(
                DiagnosticLevel.Info,
                "focus",
                "in front before the change: '" + before + "'; 1 s after: '" + oneSecond + "'; 3 s after: '" + threeSeconds + "'");
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _host.Log(DiagnosticLevel.Warning, "focus", "could not read the program in front: " + ex.Message);
        }
    }

    /// <summary>
    /// Logs every program that passes in front for 6 s, sampled each 100 ms: evidence for
    /// D-MUSICA-TELA (Playnite starts its music again when its window is activated). The name is
    /// only read again when the process in front changes (P13).
    /// </summary>
    public async Task TraceAsync(string moment)
    {
        try
        {
            var trace = new FrontTrace();
            int process = 0;
            string name = "-";
            for (var at = TimeSpan.Zero; at <= _frontTraceLength; at += _frontTraceStep)
            {
                if (at > TimeSpan.Zero)
                {
                    await _clock.Delay(_frontTraceStep);
                }

                int front = _desktop.GetForegroundProcessId();
                if (at == TimeSpan.Zero || front != process)
                {
                    process = front;
                    name = _desktop.ProgramName(front);
                }

                trace.Add(at, name);
            }

            _host.Log(DiagnosticLevel.Info, "focus", "front trace " + moment + ": " + trace.Describe());
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _host.Log(DiagnosticLevel.Warning, "focus", "could not trace the program in front: " + ex.Message);
        }
    }

    /// <summary>The overlay opened: from now until <see cref="ReleasePlaynite"/>, Playnite is told it is not active.</summary>
    public void QuietPlayniteAtOpening()
    {
        if (_host.PlayniteQuiet is { } quiet)
        {
            quiet.Begin();
            QuietPlaynite("overlay opened");
        }
    }

    /// <summary>Tells Playnite, off the UI thread, that it is not the active program
    /// (D-OVERLAY-PLAYNITE-ENTRADA): a change of the screen gives it the controller back behind the
    /// overlay. Does nothing once the overlay closed (the service knows).</summary>
    public void QuietPlaynite(string moment)
    {
        if (_host.PlayniteQuiet is not { } quiet)
        {
            return;
        }

        Task.Run(() => quiet.Quiet(moment)).Observe(_log, "overlay", "quiet Playnite");
    }

    /// <summary>Playnite takes itself for active again after its own windows (a progress window, a
    /// change of the screen): repeated while the overlay is open (D-OVERLAY-PLAYNITE-ENTRADA).</summary>
    public void KeepPlayniteQuiet(TimeSpan now)
    {
        if (!GivingFront && now >= _nextPlayniteQuiet)
        {
            _nextPlayniteQuiet = now + _playniteQuietInterval;
            _host.PlayniteQuiet?.Keep();
        }
    }

    /// <summary>The overlay closed and the focus went back.</summary>
    public void ReleasePlaynite() => _host.PlayniteQuiet?.Release();

    public static string Describe(FocusOutcome outcome) => outcome switch
    {
        FocusOutcome.AlreadyInFront => "it was already in front",
        FocusOutcome.Direct => "first request",
        FocusOutcome.AfterInput => "after an unassigned key press",
        FocusOutcome.AttachedInput => "after joining the input of the window in front",
        FocusOutcome.Delayed => "a moment after the request",
        _ => "refused",
    };

    private static string Token(FocusOutcome outcome) => outcome switch
    {
        FocusOutcome.AlreadyInFront => "already-in-front",
        FocusOutcome.Direct => "direct",
        FocusOutcome.AfterInput => "after-input",
        FocusOutcome.AttachedInput => "attached-input",
        FocusOutcome.Delayed => "delayed",
        _ => "refused",
    };
}

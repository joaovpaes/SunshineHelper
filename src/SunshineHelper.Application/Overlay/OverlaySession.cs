using SunshineHelper.Application.Controller;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// Owns the overlay while it is open (docs/adr/0015-overlay-pelo-controle.md, PR F): opens the
/// window when the combo fires, reads the controller to move through it, closes it (B, or the
/// stream ending) and gives the focus back to what was in front. What each press asks for is done
/// by a class of its own, one per subject (ROADMAP REF2). Everything here runs on the UI thread.
/// The rules of the menu are in <see cref="OverlayModel"/> and <see cref="GamepadNavigator"/>,
/// tested without a window.
/// </summary>
public sealed class OverlaySession
{
    /// <summary>A frame this late is logged: the controller presses of 250 ms or more arrive together.</summary>
    private static readonly TimeSpan _slowFrame = TimeSpan.FromMilliseconds(250);

    private static readonly TimeSpan _slowFrameLogGap = TimeSpan.FromSeconds(5);

    /// <summary>The longest the game waits for the way out, which takes 600 ms.</summary>
    private static readonly TimeSpan _longestWayOut = TimeSpan.FromSeconds(2);

    private readonly IOverlayServices _host;
    private readonly OverlayHostLog _fireLog;
    private readonly IOverlayDesktop _desktop;
    private readonly IOverlayClock _clock;
    private readonly IOverlayTicker _timer;
    private readonly OverlayPresenter _screen;
    private readonly OverlayActionWatch _actions;
    private readonly OverlayFocus _focus;
    private readonly OverlayFreeze _freeze;
    private readonly OverlayInputGate _input;
    private readonly OverlayWarmUp _warmUp;
    private readonly OverlayOpening _opening;
    private readonly OverlaySessionChanges _changes;
    private readonly OverlayProfileSaving _profiles;
    private readonly OverlayFeatureRows _features;
    private readonly OverlayStatusWatch _watch;
    private readonly OverlayWindowsTab _windows;
    private readonly OverlayControlTab _control;
    private readonly OverlayLeaving _leaving;
    private readonly OverlayProblemTab _problem;
    private readonly OverlayDesktopMode _desktopMode;
    private readonly OverlayFrameTally _frames = new();

    private bool _closing;
    private TimeSpan? _lastTick;
    private TimeSpan _nextSlowFrameLog;

    /// <summary>The app passes itself, <c>WindowsOverlayDesktop</c> and
    /// <c>DispatcherOverlayClock</c>; the characterization tests pass fakes (ROADMAP PC2a) and read the controller
    /// at each frame (<paramref name="readInputOnOwnThread"/> false).</summary>
    public OverlaySession(IOverlayServices host, IOverlayDesktop desktop, IOverlayClock clock, bool readInputOnOwnThread = true)
    {
        _host = host;
        _fireLog = new OverlayHostLog(host);
        _desktop = desktop;
        _clock = clock;
        _screen = new OverlayPresenter(host, desktop);
        _actions = new OverlayActionWatch(host, _fireLog, _screen);
        _focus = new OverlayFocus(host, desktop, clock, _screen, _fireLog);
        _timer = clock.CreateTicker(TimeSpan.FromMilliseconds(16));
        _input = new OverlayInputGate(host, clock, readInputOnOwnThread);
        _freeze = new OverlayFreeze(host, desktop, clock, () => _screen.Window is null && !_closing);
        _warmUp = new OverlayWarmUp(host, desktop, clock, _screen);
        _opening = new OverlayOpening(host, desktop, clock, _fireLog, _screen, _focus, _freeze, _input, _warmUp, StartTicking, NoteScreen);
        _changes = new OverlaySessionChanges(host, desktop, _fireLog, _screen, _focus);
        _profiles = new OverlayProfileSaving(host, _screen, _changes);
        _features = new OverlayFeatureRows(host, clock, _screen);
        _watch = new OverlayStatusWatch(host, desktop, clock, _fireLog, _screen, _freeze, _changes, _features, Close);
        _windows = new OverlayWindowsTab(host, desktop, clock, _fireLog, _screen, _input, _freeze, _focus, CloseAsync);
        _control = new OverlayControlTab(host, _actions, _screen, _input);
        _leaving = new OverlayLeaving(host, clock, _fireLog, _screen, _input, _focus, CloseAsync, CloseBeforeTheGameAsync);
        _problem = new OverlayProblemTab(host, desktop, _screen, package => PackageCreated?.Invoke(package));
        _desktopMode = new OverlayDesktopMode(host, _screen, _input, _freeze, _focus, CloseAsync);
        _timer.Tick += OnTick;
    }

    /// <summary>True while the overlay window is on screen, while it is closing (waiting for the
    /// buttons to be released) or while it waits for the game to freeze before it appears (Q2b): the
    /// combo does not open it again.</summary>
    public bool IsOpen => _screen.Window is not null || _closing || _opening.Waiting;

    /// <summary>Called wherever <see cref="IsOpen"/> changes, for the parts of the app that look at the screen
    /// (ADR 0069).</summary>
    private void NoteScreen() => _host.Live.ScreenChanged(LiveScreens.Overlay, IsOpen);

    /// <summary>A diagnostic package was made from here; the app window shows what was hidden.</summary>
    public event Action<CreatedPackage>? PackageCreated;

    /// <summary>What the overlay shows right now, for the <c>--ui-test</c> mode (ROADMAP TA5b): which
    /// screen, which row, the question and the note. Read-only; nothing in the app depends on it.</summary>
    public OverlayProbe Probe => new(_screen.Model.Screen, _screen.Model.Selected, _screen.Model.Confirming, _screen.Note, _screen.NoteKind, _screen.StartNote);

    /// <summary>Opens the overlay. Does nothing when it is already open.</summary>
    public void Open()
    {
        if (IsOpen)
        {
            return;
        }

        TimeSpan openStarted = _clock.Elapsed;
        _opening.Begin();
        _focus.Begin(_host.Settings.Current.Controller.Overlay.TakeFocus);
        _screen.Begin();
        _changes.Begin();
        _features.Begin();
        _watch.Begin();

        _screen.Model.ConfigureShortcuts(new ShortcutsModel(_host.Settings.Current.Shortcuts.Effective()));
        _screen.Model.ConfigureControl(new ControlModel(_host.Settings.Current, null));
        _screen.Model.ConfigureWindows(new WindowsModel(_windows.List(), new WindowRules(_host.Settings.Current, null)));
        _screen.Model.ConfigurePackage();
        if (_problem.MarkProblemOn)
        {
            _screen.Model.ConfigureMarkProblem();
        }

        if (_desktopMode.Offered)
        {
            _screen.Model.ConfigureDesktopMode();
        }

        _screen.Model.ConfigureBackToPlaynite();
        _screen.Model.ConfigureCloseGame();
        _screen.Model.ConfigureEndSession();
        _screen.Model.ConfigureRtssOsd();

        if (_features.HideCursorOn)
        {
            _screen.Model.ConfigureMouse();
        }

        _windows.Begin();

        _opening.Start(openStarted);
    }

    /// <summary>The window is on screen: the frames start.</summary>
    private void StartTicking()
    {
        _lastTick = null;
        _frames.Restart();
        _timer.Start();
    }

    /// <summary>The first showing of the window, paid when a stream starts; see <see cref="OverlayWarmUp"/>.</summary>
    public Task WarmUpAsync() => IsOpen ? Task.CompletedTask : _warmUp.RunAsync();

    /// <summary>Closes the overlay; see <see cref="CloseAsync"/>.</summary>
    public void Close() => CloseAsync().Observe(_fireLog, "overlay", "close");

    /// <summary>Closes the overlay, lets a paused game run again and, when the overlay took the
    /// focus, gives it back, in that order (docs/adr/0019-pausar-o-jogo-e-combos-menos-intrusivos.md,
    /// section 2): a frozen game cannot take the focus or the keys of a shortcut.</summary>
    public Task CloseAsync() => LeaveAsync(gameLeaves: null);

    /// <summary>Closes the overlay for what closes the game next (<paramref name="why"/>, for the log): the game stays paused
    /// until the window is gone. Running, and with the curtain coming in at the same time, it took the way out from 170 to 30
    /// frames per second (D-OVERLAY-FECHAR-TRAVA).</summary>
    private Task CloseBeforeTheGameAsync(string why) => LeaveAsync(why);

    private async Task LeaveAsync(string? gameLeaves)
    {
        if (_opening.Waiting)
        {
            // Not on screen yet: the opening ends here instead.
            _opening.Cancel();
            return;
        }

        if (_screen.Window is null)
        {
            return;
        }

        _timer.Stop();
        if (_frames.Describe() is { } frames)
        {
            _host.Log(DiagnosticLevel.Info, "overlay", DiagnosticEvents.OverlayFrames, frames);
        }

        // A recording in progress ends without saving, and the watcher's combos work again.
        _screen.Model.Control?.AbortRecording();
        _control.ShowNotice();
        _input.ReleaseSuspension();

        IOverlaySurface window = _screen.Window;
        _screen.Detach();
        window.Close();

        nint previous = _focus.TakePrevious();

        _closing = true;
        try
        {
            if (gameLeaves is not null)
            {
                await WaitUntilGoneAsync(window);
            }

            // The button that closed the overlay (B, A on a shortcut, the combo) is still down:
            // the game stays paused, and without the focus, until it is up, or it reads it as a
            // press of its own.
            await _input.WaitForReleaseAsync();

            if (gameLeaves is null)
            {
                await _freeze.ResumeOnCloseAsync();
            }
            else
            {
                await _freeze.ReleaseAsync(gameLeaves);
            }

            if (previous != 0)
            {
                // Not on this thread: it is drawing the way out, and Windows may take long to answer.
                var outcome = await _desktop.FocusAsync(previous);
                _host.Log(
                    DiagnosticLevel.Info,
                    "overlay",
                    outcome == FocusOutcome.Refused
                        ? "closed; Windows did not give the focus back to the window that had it"
                        : "gave the focus back to the game (" + OverlayFocus.Describe(outcome) + ")");
            }
        }
        finally
        {
            _input.Stop();
            _closing = false;
            NoteScreen();
        }

        // After the focus went back: Playnite in front takes the controller again (D-OVERLAY-PLAYNITE-ENTRADA).
        _focus.ReleasePlaynite();
        _host.Log(DiagnosticLevel.Info, "overlay", "closed");
        _focus.TraceAsync("after the overlay closed").Observe(_fireLog, "overlay", "trace front");
    }

    /// <summary>The way out of the window, to its end. A window that does not go away never keeps the game paused (P2).</summary>
    private async Task WaitUntilGoneAsync(IOverlaySurface window)
    {
        Task gone = window.WaitUntilGoneAsync();
        if (await Task.WhenAny(gone, _clock.Delay(_longestWayOut)) != gone)
        {
            _host.Log(DiagnosticLevel.Warning, "overlay", "the window was still there 2 s after closing; the game runs again anyway");
        }
    }

    private void OnTick()
    {
        if (_screen.Window is null || !_input.Started)
        {
            return;
        }

        var now = _clock.Elapsed;
        NoteSlowFrame(now);
        _frames.Tick(now, _screen.Model.Screen, _changes.ChangingDisplay);
        _focus.KeepPlayniteQuiet(now);

        var held = _input.Read(now);
        if (_opening.Hidden)
        {
            // Nothing to see yet: a button pressed now is not a choice in the overlay.
            _input.Rearm(held);
            return;
        }

        bool changed = false;
        if (_screen.Model.ControlSuspendsCombos)
        {
            // A recording owns the buttons: nothing is a press, and what is held now must not
            // count as one when the recording is over.
            _input.Rearm(held);
            if (!_screen.Busy)
            {
                var request = _screen.Model.FeedControl(_input.Sample(held));
                changed = _control.AfterReading(request);
            }
        }
        else
        {
            foreach (var press in _input.Presses(now))
            {
                if (_screen.Busy)
                {
                    continue;
                }

                var request = _screen.Model.Handle(press);
                if (!Run(request))
                {
                    return;
                }

                _input.SyncSuspension(_screen.Model.ControlSuspendsCombos);
                _control.ShowNotice();
                _profiles.ShowSaveRefusal();
                changed = true;
            }
        }

        _windows.Tick(now);

        _watch.Tick(now);

        if (changed)
        {
            _screen.Render();
        }
    }

    /// <summary>Does what a press asked for. False when the overlay is on its way out: the rest of the frame is
    /// not for it.</summary>
    private bool Run(OverlayRequest request)
    {
        switch (request)
        {
            case OverlayRequest.Close:
                Close();
                return false;
            case OverlayRequest.RestoreNow:
                _actions.Start(_changes.RestoreNowAsync, "restore now", "Overlay.RestoreFailed");
                break;
            case OverlayRequest.ApplyChange:
                _actions.Start(_changes.ApplyAsync, "apply change", "Overlay.ChangeFailed");
                break;
            case OverlayRequest.SaveControl:
                _control.Save();
                break;
            case OverlayRequest.SaveProfile:
                _actions.Start(_profiles.SaveAsync, "save to profile", "Overlay.Adjust.SaveFailed");
                break;
            case OverlayRequest.CreateProfile:
                _actions.Start(_profiles.CreateAsync, "create profile", "Overlay.NewProfile.Failed");
                break;
            case OverlayRequest.ToggleRtssOsd:
                _actions.Start(_features.ToggleRtssOsdAsync, "toggle RTSS statistics", "Overlay.RtssOsd.Failed");
                break;
            case OverlayRequest.ToggleMouse:
                _actions.Start(_features.ToggleMouseAsync, "toggle mouse pointer", "Overlay.Mouse.Failed");
                break;
            case OverlayRequest.OpenRtss:
                _actions.Start(_features.OpenRtssAsync, "open RTSS", "Overlay.Rtss.Failed");
                break;
            case OverlayRequest.CreatePackage:
                _problem.CreatePackageAsync().Observe(_fireLog, "overlay", "create package");
                break;
            case OverlayRequest.MarkProblem:
                _problem.MarkProblemAsync().Observe(_fireLog, "overlay", "mark problem");
                break;
            case OverlayRequest.BringWindowToFront:
                if (_screen.Model.PendingWindow is { } chosen)
                {
                    _actions.Start(() => _windows.BringToFrontAsync(chosen), "bring window to front", "Overlay.Windows.FocusRefused");
                }

                return false;
            case OverlayRequest.BackToPlaynite:
                _actions.Start(_windows.BackToPlayniteAsync, "back to Playnite", "Overlay.Windows.FocusRefused");
                return false;
            case OverlayRequest.CloseGame:
                _actions.Start(_leaving.CloseGameAsync, "close the game", "Overlay.CloseGame.Unavailable");
                return false;
            case OverlayRequest.EndSession:
                _actions.Start(_leaving.EndSessionAsync, "end session", "EndAlert.Playnite.Hint");
                return false;
            case OverlayRequest.OpenDesktopMode:
                _actions.Start(_desktopMode.OpenAsync, "open the desktop mode", "Overlay.DesktopMode.Failed");
                return false;
            case OverlayRequest.CloseWindow:
            case OverlayRequest.EndWindow:
                _actions.Start(() => _windows.RunActionAsync(request), "run window action", "Overlay.Windows.Error");
                break;
            case OverlayRequest.SendShortcut:
                if (_screen.Model.PendingShortcut is { } shortcut)
                {
                    _leaving.SendShortcutAsync(shortcut).Observe(_fireLog, "overlay", "send shortcut");
                }

                return false;
            default:
                break;
        }

        return true;
    }

    /// <summary>Logs a frame that came late (at most one line every 5 s): presses read meanwhile
    /// arrive together, which is how a second A got lost (D-OVERLAY-FECHAR-SEGUNDO-A).</summary>
    private void NoteSlowFrame(TimeSpan now)
    {
        if (_lastTick is { } last && now - last >= _slowFrame && now >= _nextSlowFrameLog)
        {
            _nextSlowFrameLog = now + _slowFrameLogGap;
            int late = (int)(now - last).TotalMilliseconds;
            _host.Log(
                DiagnosticLevel.Info,
                "overlay",
                DiagnosticEvents.OverlaySlowFrame,
                string.Create(System.Globalization.CultureInfo.InvariantCulture, $"slow frame: {late} ms since the last one (screen {_screen.Model.Screen}); the controller is read in between"));
        }

        _lastTick = now;
    }
}

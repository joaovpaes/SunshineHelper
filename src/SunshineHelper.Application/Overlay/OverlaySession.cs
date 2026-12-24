using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Keyboard;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// Owns the overlay while it is open (docs/adr/0015-overlay-pelo-controle.md, PR F): opens the
/// window when the combo fires, reads the controller to move through it, runs "Restore now",
/// closes it (B, or the stream ending) and gives the focus back to what was in front. Everything
/// here runs on the UI thread. The rules of the menu are in <see cref="OverlayModel"/> and
/// <see cref="GamepadNavigator"/>, tested without a window.
/// </summary>
public sealed partial class OverlaySession
{
    private static readonly TimeSpan _statusInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan _shortcutDelay = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan _windowsInterval = TimeSpan.FromSeconds(2);

    /// <summary>A frame this late is logged: the controller presses of 250 ms or more arrive together.</summary>
    private static readonly TimeSpan _slowFrame = TimeSpan.FromMilliseconds(250);

    private static readonly TimeSpan _slowFrameLogGap = TimeSpan.FromSeconds(5);

    private readonly IOverlayServices _host;
    private readonly OverlayHostLog _fireLog;
    private readonly IOverlayDesktop _desktop;
    private readonly IOverlayClock _clock;
    private readonly IOverlayTicker _timer;
    private readonly OverlayPresenter _screen;
    private readonly OverlayFocus _focus;
    private readonly OverlayFreeze _freeze;
    private readonly OverlayInputGate _input;
    private readonly OverlayFrameTally _frames = new();

    // True while resolution, HDR or FPS are being changed or put back: the frame tally counts those waits apart (PV3).
    private bool _changingDisplay;
    private bool _closing;
    private int _streamEndsAtRestore;
    private bool _checkingStatus;
    private TimeSpan _nextStatusCheck;
    private bool _configured;
    private string? _sessionId;
    private OverlayScreen _lastScreen;
    private TimeSpan _nextWindowsRefresh;
    private TimeSpan? _lastTick;
    private TimeSpan _nextSlowFrameLog;
    private bool _refreshingWindows;
    private bool _makingPackage;
    private bool _opening;
    private TaskCompletionSource? _openCancelled;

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
        _focus = new OverlayFocus(host, desktop, clock, _screen, _fireLog);
        _timer = clock.CreateTicker(TimeSpan.FromMilliseconds(16));
        _input = new OverlayInputGate(host, clock, readInputOnOwnThread);
        _freeze = new OverlayFreeze(host, desktop, clock, () => _screen.Window is null && !_closing);
        _timer.Tick += OnTick;
    }

    /// <summary>True while the overlay window is on screen, while it is closing (waiting for the
    /// buttons to be released) or while it waits for the game to freeze before it appears (Q2b): the
    /// combo does not open it again.</summary>
    public bool IsOpen => _screen.Window is not null || _closing || _opening;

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
        _steps = new StepTimes(() => _clock.Elapsed);
        _focus.Begin(_host.Settings.Current.Controller.Overlay.TakeFocus);
        _screen.Begin();
        _configured = false;
        _sessionId = null;
        _timeoutNote = null;
        _hidden = false;
        _game = null;
        _nextGameRead = TimeSpan.Zero;
        _nextRtssRead = TimeSpan.Zero;
        _nextOsdRead = TimeSpan.Zero;
        _nextStatusCheck = TimeSpan.Zero;

        _screen.Model.ConfigureShortcuts(new ShortcutsModel(_host.Settings.Current.Shortcuts.Effective()));
        _screen.Model.ConfigureControl(new ControlModel(_host.Settings.Current, null));
        _screen.Model.ConfigureWindows(new WindowsModel(ListWindows(), new WindowRules(_host.Settings.Current, null)));
        _screen.Model.ConfigurePackage();
        if (MarkProblemOn)
        {
            _screen.Model.ConfigureMarkProblem();
        }

        _screen.Model.ConfigureBackToPlaynite();
        _screen.Model.ConfigureCloseGame();
        _endSessionRead = false;
        _screen.Model.ConfigureEndSession();
        _screen.Model.ConfigureRtssOsd();

        if (HideCursorOn)
        {
            _screen.Model.ConfigureMouse();
        }

        _lastScreen = OverlayScreen.Home;
        _nextWindowsRefresh = TimeSpan.Zero;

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
        _steps.Mark("prepare");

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
                _steps.Mark("unlock");
            }

            _opening = true;
            NoteScreen();
            _openCancelled = new TaskCompletionSource();
            FreezeThenShowAsync(openStarted, pauseTarget, frontBefore).Observe(_fireLog, "overlay", "freeze then show");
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
        NoteScreen();
        _windowWarm = true;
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
        ForegroundWindow? elevatedFront = null;
        string focus = "off";
        if (_focus.Wanted && oneRun is null)
        {
            (focus, elevatedFront) = _focus.TakeAtShow(window, pauseTarget, frontAtShow);
            _steps?.Mark("focus");
        }

        _input.Start();
        _host.Log(DiagnosticLevel.Info, "overlay", "opened");
        _focus.QuietPlayniteAtOpening();
        _screen.Render();
        _lastTick = null;
        _frames.Restart();
        _timer.Start();
        int openMs = (int)(_clock.Elapsed - openStarted).TotalMilliseconds;
        if (_steps is { } steps)
        {
            steps.Mark("draw");
            _host.Log(DiagnosticLevel.Info, "overlay", DiagnosticEvents.OverlayOpenSteps, steps.Describe("open steps"));
        }

        if (oneRun is not null)
        {
            RevealAfterOneRunAsync(window, pauseTarget, _desktop.ProgramName(frontBefore), openStarted, openMs, oneRun).Observe(_fireLog, "overlay", "reveal after one run");
            return;
        }

        if (_focus.Wanted)
        {
            _focus.ConfirmAsync(window).Observe(_fireLog, "overlay", "confirm focus");
        }

        if (early is not null)
        {
            LogOpenReportAsync(window, focus, _desktop.ProgramName(frontBefore), early.Report, openMs, early.Freeze).Observe(_fireLog, "overlay", "log open report");
            AfterFreezeFirstAsync(early).Observe(_fireLog, "overlay", "after freeze first");
            if (elevatedFront is not null)
            {
                _focus.ThroughTaskAsync(elevatedFront, "when it opened").Observe(_fireLog, "overlay", "take front through task");
            }

            return;
        }

        LogOpenReportAsync(window, focus, _desktop.ProgramName(frontBefore), Task.FromResult("kept-from-before"), openMs).Observe(_fireLog, "overlay", "log open report");

        if (elevatedFront is not null)
        {
            _focus.ThroughTaskAsync(elevatedFront, "when it opened").Observe(_fireLog, "overlay", "take front through task");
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

    /// <summary>Closes the overlay; see <see cref="CloseAsync"/>.</summary>
    public void Close() => _ = CloseAsync();

    /// <summary>Closes the overlay, lets a paused game run again and, when the overlay took the
    /// focus, gives it back, in that order (docs/adr/0019-pausar-o-jogo-e-combos-menos-intrusivos.md,
    /// section 2): a frozen game cannot take the focus or the keys of a shortcut.</summary>
    public async Task CloseAsync()
    {
        if (_opening)
        {
            // Not on screen yet: the opening ends here instead (FreezeThenShowAsync).
            _openCancelled?.TrySetResult();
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
        ShowControlNotice();
        _input.ReleaseSuspension();

        IOverlaySurface window = _screen.Window;
        _screen.Detach();
        window.Close();

        nint previous = _focus.TakePrevious();

        _closing = true;
        try
        {
            // The button that closed the overlay (B, A on a shortcut, the combo) is still down:
            // the game stays paused, and without the focus, until it is up, or it reads it as a
            // press of its own.
            await _input.WaitForReleaseAsync();

            await _freeze.ResumeOnCloseAsync();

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

    /// <summary>The 10-minute limit of the pause, checked once a second while the overlay is open.</summary>
    private async Task CheckPauseLimitAsync()
    {
        if (await _freeze.CheckLimitAsync() && _screen.Window is not null)
        {
            _screen.Say(OverlayNoteKind.Info, "Overlay.PauseExpired");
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
        _frames.Tick(now, _screen.Model.Screen, _changingDisplay);
        _focus.KeepPlayniteQuiet(now);

        var held = _input.Read(now);
        if (_hidden)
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
                changed = AfterControl(request);
            }
        }
        else
        {
            foreach (var press in _input.Presses(held, now))
            {
                if (_screen.Busy)
                {
                    continue;
                }

                var request = _screen.Model.Handle(press);
                switch (request)
                {
                    case OverlayRequest.Close:
                        Close();
                        return;
                    case OverlayRequest.RestoreNow:
                        RestoreNowAsync().Observe(_fireLog, "overlay", "restore now");
                        break;
                    case OverlayRequest.ApplyChange:
                        ApplyChangeAsync().Observe(_fireLog, "overlay", "apply change");
                        break;
                    case OverlayRequest.SaveControl:
                        SaveControlAsync().Observe(_fireLog, "overlay", "save control");
                        break;
                    case OverlayRequest.SaveProfile:
                        SaveToProfileAsync().Observe(_fireLog, "overlay", "save to profile");
                        break;
                    case OverlayRequest.CreateProfile:
                        CreateProfileAsync().Observe(_fireLog, "overlay", "create profile");
                        break;
                    case OverlayRequest.ToggleRtssOsd:
                        ToggleRtssOsdAsync().Observe(_fireLog, "overlay", "toggle RTSS statistics");
                        break;
                    case OverlayRequest.ToggleMouse:
                        ToggleMouseAsync().Observe(_fireLog, "overlay", "toggle mouse pointer");
                        break;
                    case OverlayRequest.OpenRtss:
                        OpenRtssAsync().Observe(_fireLog, "overlay", "open RTSS");
                        break;
                    case OverlayRequest.CreatePackage:
                        CreatePackageAsync().Observe(_fireLog, "overlay", "create package");
                        break;
                    case OverlayRequest.MarkProblem:
                        MarkProblemAsync().Observe(_fireLog, "overlay", "mark problem");
                        break;
                    case OverlayRequest.BringWindowToFront:
                        if (_screen.Model.PendingWindow is { } chosen)
                        {
                            BringWindowToFrontAsync(chosen).Observe(_fireLog, "overlay", "bring window to front");
                        }

                        return;
                    case OverlayRequest.BackToPlaynite:
                        BackToPlayniteAsync().Observe(_fireLog, "overlay", "back to Playnite");
                        return;
                    case OverlayRequest.CloseGame:
                        CloseGameAsync().Observe(_fireLog, "overlay", "close the game");
                        return;
                    case OverlayRequest.EndSession:
                        EndSessionAsync().Observe(_fireLog, "overlay", "end session");
                        return;
                    case OverlayRequest.CloseWindow:
                    case OverlayRequest.EndWindow:
                        RunWindowActionAsync(request).Observe(_fireLog, "overlay", "run window action");
                        break;
                    case OverlayRequest.SendShortcut:
                        if (_screen.Model.PendingShortcut is { } shortcut)
                        {
                            SendShortcutAsync(shortcut).Observe(_fireLog, "overlay", "send shortcut");
                        }

                        return;
                    default:
                        break;
                }

                _input.SyncSuspension(_screen.Model.ControlSuspendsCombos);
                ShowControlNotice();
                ShowSaveRefusal();
                changed = true;
            }
        }

        if (_screen.Model.Screen != _lastScreen)
        {
            _lastScreen = _screen.Model.Screen;
            if (_screen.Model.Screen == OverlayScreen.Windows)
            {
                RefreshWindowsAsync().Observe(_fireLog, "overlay", "refresh windows");
            }
        }
        else if (_screen.Model.Screen == OverlayScreen.Windows && now >= _nextWindowsRefresh && !_refreshingWindows && !_screen.Busy)
        {
            RefreshWindowsAsync().Observe(_fireLog, "overlay", "refresh windows");
        }

        if (now >= _nextStatusCheck && !_checkingStatus)
        {
            _nextStatusCheck = now + _statusInterval;
            RefreshStatusAsync().Observe(_fireLog, "overlay", "refresh status");
        }

        if (changed)
        {
            _screen.Render();
        }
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

    /// <summary>Looks at the session once a second: updates the line at the top and closes the
    /// overlay when the stream is over (unless the user restored from here, which clears the
    /// session on purpose).</summary>
    private async Task RefreshStatusAsync()
    {
        _checkingStatus = true;
        try
        {
            var status = await _host.Status.ReadAsync(CancellationToken.None);
            await CheckPauseLimitAsync();
            await RefreshNowPlayingAsync(status);
            await RefreshRtssAsync(status);
            await RefreshEndSessionAsync();
            await RefreshRtssOsdAsync(status);
            RefreshCursor(status);
            if (_screen.Window is null)
            {
                return;
            }

            if (_screen.Model.Restored)
            {
                // The session is gone on purpose; only the end of the stream closes the overlay now.
                if (_host.StreamEndCount != _streamEndsAtRestore)
                {
                    Close();
                    return;
                }

                _screen.ShowStatus(_screen.Text("Overlay.Status.Restored"), idle: true);
            }
            else if (status.Kind == SessionStatusKind.Idle)
            {
                Close();
                return;
            }
            else
            {
                if (!_configured && status.Kind == SessionStatusKind.Active)
                {
                    ConfigureScreens(status);
                }

                _screen.Model.Control?.Update(_host.Settings.Current, status.Active?.ProfileId ?? status.ProfileId);
                _screen.ShowStatus(StatusText(status), idle: false);
            }

            _screen.Render();
        }
        finally
        {
            _checkingStatus = false;
        }
    }

    /// <summary>Gives the Profiles and Adjust screens what they need from the session on disk.
    /// Without a session id or anything known about what is in effect (a snapshot from before
    /// ADR 0018 whose profile was deleted), the two entries stay unavailable.</summary>
    private void ConfigureScreens(SessionStatus status)
    {
        _configured = true;

        var settings = _host.Settings.Current;
        ActiveEnvironment? active = status.Active;
        if (active is null && status.ProfileId is { } profileId)
        {
            foreach (var profile in settings.Profiles)
            {
                if (string.Equals(profile.Id, profileId, StringComparison.Ordinal))
                {
                    active = ActiveEnvironment.FromProfile(profile, status.Client);
                    break;
                }
            }
        }

        if (status.SessionId is null || active is null)
        {
            _host.Log(DiagnosticLevel.Info, "overlay", "profiles and adjustments are off: the session does not say what is in effect");
            return;
        }

        var client = status.Client ?? new ClientRequest { Name = status.ClientName };
        string? deviceProfile = ClientProfileSelector.Select(settings, client)?.Id;
        _sessionId = status.SessionId;
        _screen.Model.Configure(
            new ProfilesModel(settings.Profiles, client, active.ProfileId, deviceProfile),
            new AdjustModel(active, settings.Profiles, client, _desktop.ScreenResolutions()));
        OfferNewProfile(settings);
    }

    /// <summary>After a reading fed to a recording: keeps the watcher's combos suspended (or not)
    /// as the recording needs, starts a save when one is asked for and shows how it ended. True
    /// when what is on screen must be drawn again.</summary>
    private bool AfterControl(OverlayRequest request)
    {
        _input.SyncSuspension(_screen.Model.ControlSuspendsCombos);
        if (request == OverlayRequest.SaveControl)
        {
            SaveControlAsync().Observe(_fireLog, "overlay", "save control");
        }

        ShowControlNotice();

        return _input.RecordingChanged(_screen.Model.Control);
    }

    private void ShowControlNotice()
    {
        var notice = _screen.Model.Control?.TakeNotice() ?? ControlNotice.None;
        if (notice == ControlNotice.None)
        {
            return;
        }

        _screen.Say(notice is ControlNotice.Cancelled or ControlNotice.Aborted ? OverlayNoteKind.Info : OverlayNoteKind.Warn, "Overlay.Control.Notice." + notice);
        _host.Log(DiagnosticLevel.Info, "overlay", "combo recording ended without saving: " + notice);
    }

    private async Task SaveControlAsync()
    {
        var edit = _screen.Model.Control?.PendingEdit;
        string log = _screen.Model.Control?.PendingEditLog ?? "settings";
        if (edit is null)
        {
            _screen.Model.ControlSaveFinished(succeeded: false);
            return;
        }

        _screen.Busy = true;
        _screen.Say(OverlayNoteKind.Info, "Overlay.Control.Saving");
        _screen.Render();

        string? error = null;
        string cause = FailureCause.Unknown;
        try
        {
            await _host.UpdateSettingsAsync(edit, CancellationToken.None);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.IO.IOException or UnauthorizedAccessException)
        {
            error = ex.Message;
            cause = FailureCause.Key(ex);
        }

        _screen.Busy = false;
        _screen.Model.ControlSaveFinished(succeeded: error is null);
        if (error is null)
        {
            _screen.Say(OverlayNoteKind.Ok, "Overlay.Control.Saved");
            _host.Log(DiagnosticLevel.Info, "overlay", "controller settings saved: " + log);
        }
        else
        {
            _screen.Say(OverlayNoteKind.Warn, "Overlay.Control.SaveFailed", _screen.Text(cause));
            _host.Log(DiagnosticLevel.Warning, "overlay", "controller settings not saved (" + log + "): " + error);
        }

        _screen.Model.Control?.Update(_host.Settings.Current, _screen.Model.Control.ProfileId);
        if (_screen.Window is not null)
        {
            _screen.Render();
        }
    }

    /// <summary>The windows on the desktop now; empty (with a line in the log) when Windows
    /// refuses to list them.</summary>
    private IReadOnlyList<DesktopWindow> ListWindows()
    {
        try
        {
            return _host.WindowActions.List();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _host.Log(DiagnosticLevel.Warning, "windows", "could not list the windows: " + ex.Message);
            return [];
        }
    }

    /// <summary>Reads the list and the rules again (on opening the screen, every 2 s while it is
    /// on, and after each action); the selection stays on the same window.</summary>
    private async Task RefreshWindowsAsync()
    {
        if (_refreshingWindows)
        {
            return;
        }

        _refreshingWindows = true;
        try
        {
            WindowRules rules = await _host.WindowActions.ReadRulesAsync(CancellationToken.None);
            var list = ListWindows();
            if (_screen.Window is null || _screen.Model.Windows is not { } windows)
            {
                return;
            }

            windows.Update(list, rules);
            _screen.Render();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _host.Log(DiagnosticLevel.Warning, "windows", "could not refresh the list: " + ex.Message);
        }
        finally
        {
            _refreshingWindows = false;
            _nextWindowsRefresh = _clock.Elapsed + _windowsInterval;
        }
    }

    /// <summary>
    /// A on the Windows screen (docs/adr/0021-tela-janelas-do-overlay.md, addendum of
    /// 2026-11-29). The chosen window is asked for the focus while the overlay is still open:
    /// the overlay is usually the window in front, and Windows lets the program in front give
    /// the focus away, while a program in the background is often refused. If Windows refuses,
    /// the overlay stays open and says so. A frozen game runs again first only when it is the
    /// window chosen; for any other window it stays frozen until it is back in front.
    /// </summary>
    private async Task BringWindowToFrontAsync(DesktopWindow chosen)
    {
        string name = chosen.Process?.Name ?? "an unknown program";
        _screen.Busy = true;

        bool toPausedGame = _host.Pause.IsPausedGame(chosen.Process);
        if (toPausedGame)
        {
            // A frozen game cannot take the focus. The A that chose it is still down: the game
            // stays frozen until it is up, or it reads it as a press of its own.
            await _input.WaitForReleaseAsync();
            await _freeze.ReleaseAsync("the game is brought to the front");
        }

        if (_screen.Window is null)
        {
            // Closed meanwhile (the stream ended).
            return;
        }

        bool restored = _desktop.Restore(chosen.Handle);
        var outcome = _desktop.Focus(chosen.Handle);
        string restoredText = restored ? ", restored from minimized" : string.Empty;
        if (outcome == FocusOutcome.Refused)
        {
            _host.Log(DiagnosticLevel.Warning, "windows", "Windows did not bring '" + name + "' to the front" + restoredText + "; the overlay stays open");
            _screen.Busy = false;
            _screen.Model.Windows?.ActionFinished();
            _screen.Say(OverlayNoteKind.Warn, "Overlay.Windows.FocusRefused");
            _screen.Render();
            return;
        }

        _host.Log(DiagnosticLevel.Info, "windows", "brought '" + name + "' to the front (" + OverlayFocus.Describe(outcome) + restoredText + ")");

        if (!toPausedGame && _host.Pause.IsPaused)
        {
            _freeze.Hold(name);
        }

        _focus.ForgetPrevious();
        _screen.Busy = false;
        await CloseAsync();
    }

    /// <summary>X or Y on the Windows screen, after the confirmation. A paused game runs again
    /// first: a frozen program does not answer a request to close.</summary>
    private async Task RunWindowActionAsync(OverlayRequest request)
    {
        var windows = _screen.Model.Windows;
        if (windows?.Target is not { } target)
        {
            windows?.ActionFinished();
            return;
        }

        bool close = request == OverlayRequest.CloseWindow;
        _screen.Busy = true;
        _screen.Say(OverlayNoteKind.Info, close ? "Overlay.Windows.Closing" : "Overlay.Windows.Ending");
        _screen.Render();

        // Only the frozen game itself runs again first: a frozen program does not answer a
        // request to close. Closing or ending another window keeps the game paused.
        if (_host.Pause.IsPausedGame(target.Process))
        {
            await _freeze.ReleaseAsync("the game is closed from the overlay");
        }

        WindowActionOutcome? outcome = null;
        string? error = null;
        try
        {
            outcome = close
                ? await _host.WindowActions.CloseAsync(target, CancellationToken.None)
                : await _host.WindowActions.EndAsync(target, CancellationToken.None);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            error = ex.Message;
            _host.Log(DiagnosticLevel.Warning, "windows", (close ? "close" : "end") + " failed: " + ex.Message);
        }

        _screen.Busy = false;
        windows.ActionFinished();
        if (outcome is { } done)
        {
            string program = done.ProcessName ?? "?";
            string note = done.Status == WindowActionStatus.Blocked
                ? _screen.Text("Overlay.Windows.Block." + done.Block)
                : _screen.Fill("Overlay.Windows.Result." + done.Status, program);
            _screen.SayText(
                done.Status switch
                {
                    WindowActionStatus.Requested or WindowActionStatus.Ended => OverlayNoteKind.Ok,
                    WindowActionStatus.Gone => OverlayNoteKind.Info,
                    _ => OverlayNoteKind.Warn,
                },
                note);
        }
        else
        {
            _screen.Say(OverlayNoteKind.Warn, "Overlay.Windows.Error");
        }

        if (_screen.Window is not null)
        {
            _screen.Render();
            await RefreshWindowsAsync();
        }
    }

    /// <summary>X on the Adjust screen did nothing: says why, in the note line.</summary>
    private void ShowSaveRefusal()
    {
        var refusal = _screen.Model.Adjust?.TakeRefusal() ?? AdjustSaveBlock.None;
        if (refusal == AdjustSaveBlock.None)
        {
            return;
        }

        _screen.Say(OverlayNoteKind.Info, "Overlay.Adjust.Block." + refusal);
    }

    /// <summary>
    /// A on the "Save to profile?" question (docs/adr/0023-salvar-no-perfil-pelo-overlay.md). The
    /// profile is read again from the settings at the moment of saving, so one edited from the app
    /// in the meantime is not overwritten with old values; the session itself is not touched.
    /// </summary>
    private async Task SaveToProfileAsync()
    {
        if (_screen.Model.Adjust is not { } adjust || adjust.Active.ProfileId is not { } profileId)
        {
            return;
        }

        var edit = new ProfileSaveEdit(profileId, adjust.Client, adjust.Active.Environment);
        _screen.Busy = true;
        _screen.Say(OverlayNoteKind.Info, "Overlay.Adjust.Saving");
        _screen.Render();

        string? error = null;
        string cause = FailureCause.Unknown;
        try
        {
            await _host.UpdateSettingsAsync(edit.Apply, CancellationToken.None);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.IO.IOException or UnauthorizedAccessException)
        {
            error = ex.Message;
            cause = FailureCause.Key(ex);
        }

        _screen.Busy = false;
        string profileName = edit.Plan?.Profile.Name ?? profileId;
        if (error is not null)
        {
            _screen.Say(OverlayNoteKind.Warn, "Overlay.Adjust.SaveFailed", _screen.Text(cause));
            _host.Log(DiagnosticLevel.Warning, "overlay", "adjust: not saved to profile '" + profileName + "': " + error);
        }
        else if (edit.Outcome == ProfileSaveOutcome.Saved)
        {
            _screen.Model.ProfileSaved(_host.Settings.Current.Profiles);
            _screen.Say(OverlayNoteKind.Ok, "Overlay.Adjust.Saved", profileName);
            _host.Log(DiagnosticLevel.Info, "overlay", "adjust: saved to profile '" + profileName + "': " + edit.Describe());
        }
        else if (edit.Outcome == ProfileSaveOutcome.ProfileGone)
        {
            _screen.Say(OverlayNoteKind.Warn, "Overlay.Adjust.SaveGone");
            _host.Log(DiagnosticLevel.Warning, "overlay", "adjust: not saved: the profile is gone from the settings");
        }
        else
        {
            // Somebody saved the same values meanwhile: nothing was written.
            _screen.Model.ProfileSaved(_host.Settings.Current.Profiles);
            _screen.Say(OverlayNoteKind.Info, "Overlay.Adjust.SaveNothing");
            _host.Log(DiagnosticLevel.Info, "overlay", "adjust: nothing to save, the profile already asks for these values");
        }

        if (_screen.Window is not null)
        {
            _screen.Render();
        }
    }

    private async Task ApplyChangeAsync()
    {
        var change = _screen.Model.PendingChange;
        if (change is null || _sessionId is null)
        {
            _screen.Model.ChangeFinished(succeeded: false);
            return;
        }

        _screen.Busy = true;
        _screen.Say(OverlayNoteKind.Info, "Overlay.Applying");
        _screen.Render();
        int frontBefore = _desktop.GetForegroundProcessId();
        bool gameFrozen = _host.Pause.IsPaused;
        Resolution? screenBefore = _desktop.CurrentResolution();

        SessionChangeResult? result = null;
        string? error = null;
        _changingDisplay = true;
        try
        {
            result = await _host.ChangeEnvironmentAsync(_sessionId, change, CancellationToken.None);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            error = ex.Message;
        }
        finally
        {
            _changingDisplay = false;
        }

        _screen.Busy = false;
        bool succeeded = result is { Status: SessionChangeStatus.Changed };
        _screen.Model.ChangeFinished(succeeded);
        // A frozen game cannot redraw at a new resolution: it stays at the old size and the rest of
        // the screen would show what is under it (D-OVERLAY-RESOLUCAO-CONGELADO). Judged by the screen
        // itself, so a resolution the driver refused covers nothing.
        if (gameFrozen && _desktop.CurrentResolution() != screenBefore)
        {
            _screen.Window?.CoverBehind();
            _host.Log(DiagnosticLevel.Info, "overlay", "the resolution changed with the game frozen: covering what is behind the overlay");
        }

        _focus.QuietPlaynite("after the change");
        _focus.FollowChangeAsync(frontBefore).Observe(_fireLog, "overlay", "follow front after change");
        _focus.TraceAsync("after the change").Observe(_fireLog, "overlay", "trace front");

        string profileText = change.ProfileId ?? "-";
        if (result is { Status: SessionChangeStatus.Changed } done)
        {
            // What the start could not do no longer describes the PC.
            _screen.ClearStartNote();
            if (done.Notices.Count == 0)
            {
                _screen.Say(OverlayNoteKind.Ok, "Overlay.Applied");
                _host.Log(DiagnosticLevel.Info, "overlay", "change: done, profile '" + profileText + "'");
            }
            else
            {
                string problems = string.Join(" ", done.Problems);
                _screen.Say(OverlayNoteKind.Warn, "Overlay.AppliedWithWarnings", UserNotice.Join(done.Notices, _screen.Text));
                _host.Log(DiagnosticLevel.Warning, "overlay", "change: done with warnings, profile '" + profileText + "': " + problems);
            }
        }
        else
        {
            string reason = error ?? result?.ErrorMessage ?? string.Empty;
            _screen.Say(OverlayNoteKind.Warn, "Overlay.ChangeFailed");
            _host.Log(DiagnosticLevel.Warning, "overlay", "change: " + reason);
        }

        if (_screen.Window is not null)
        {
            _screen.Render();
        }
    }

    /// <summary>Closes the overlay so the focus goes back to the game, waits a moment for Windows
    /// to finish moving it, and only then sends the keys (they go to whatever is in front).</summary>
    private async Task SendShortcutAsync(KeyShortcut shortcut)
    {
        string name = ShortcutNames.Of(shortcut, _screen.Text);
        await CloseAsync();
        await _clock.Delay(_shortcutDelay);

        // The keys of this app never reach a window that runs as administrator (Windows drops them
        // without an error), so for such a game "Close window" goes through the same path as the
        // close-game combo instead of claiming the keys were sent.
        if (string.Equals(shortcut.Id, "closeWindow", StringComparison.Ordinal)
            && _host.CloseGame is { } closeGame
            && await TryCloseElevatedAsync(closeGame, name))
        {
            return;
        }

        var order = KeyCatalog.ToPressOrder(shortcut.Keys);
        if (order is null)
        {
            _host.Log(DiagnosticLevel.Warning, "shortcut", "'" + name + "' not sent: it has a key that is not known");
            return;
        }

        int expected = order.Count * 2;
        int accepted = _host.KeyboardSender.Send(order);
        if (accepted >= expected)
        {
            _host.Log(DiagnosticLevel.Info, "shortcut", "sent '" + name + "' (" + shortcut.KeysText() + ")");
        }
        else
        {
            string acceptedText = accepted.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string expectedText = expected.ToString(System.Globalization.CultureInfo.InvariantCulture);
            _host.Log(
                DiagnosticLevel.Warning,
                "shortcut",
                "'" + name + "' (" + shortcut.KeysText() + "): Windows accepted " + acceptedText + " of " + expectedText + " key events; a window running as administrator ignores keys from this app");
        }
    }

    private async Task<bool> TryCloseElevatedAsync(CloseGameService closeGame, string name)
    {
        try
        {
            return await closeGame.CloseElevatedWindowAsync(_host.GetGameForeground(), CancellationToken.None);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _host.Log(DiagnosticLevel.Warning, "shortcut", "'" + name + "' failed: " + ex.Message);
            return true;
        }
    }

    private async Task RestoreNowAsync()
    {
        _screen.Busy = true;
        _screen.Say(OverlayNoteKind.Info, "Overlay.Restoring");
        _screen.Render();

        string? error = null;
        _streamEndsAtRestore = _host.StreamEndCount;
        _changingDisplay = true;
        try
        {
            var response = await _host.RestoreNowAsync(CancellationToken.None);
            if (!response.Ok)
            {
                error = response.Error ?? string.Empty;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            error = ex.Message;
        }
        finally
        {
            _changingDisplay = false;
        }

        _screen.Busy = false;
        if (error is null)
        {
            _screen.Model.MarkRestored();
            _screen.ClearStartNote();
            _screen.ShowStatus(_screen.Text("Overlay.Status.Restored"), idle: true);
            _screen.Say(OverlayNoteKind.Ok, "Overlay.Restored");
            _host.Log(DiagnosticLevel.Info, "overlay", "restore now: done");
        }
        else
        {
            _screen.Say(OverlayNoteKind.Warn, "Overlay.RestoreFailed");
            _host.Log(DiagnosticLevel.Warning, "overlay", "restore now: " + error);
        }

        if (_screen.Window is not null)
        {
            _screen.Render();
        }
    }

    private string StatusText(SessionStatus status)
    {
        string? profile = ProfileName(status.Active?.ProfileId ?? status.ProfileId);

        string text;
        if (status.ClientName is { Length: > 0 } client && profile is not null)
        {
            text = _screen.Fill("Overlay.Status.ClientAndProfile", client, profile);
        }
        else
        {
            text = profile is not null
                ? _screen.Fill("Overlay.Status.Profile", profile)
                : _screen.Text("Overlay.Status.Streaming");
        }

        if (status.Active is { Adjusted: true })
        {
            text += " · " + _screen.Text("Overlay.Status.Adjusted");
        }

        return _host.Pause.IsPaused ? text + " · " + _screen.Text("Overlay.Status.GamePaused") : text;
    }

    private string? ProfileName(string? profileId)
    {
        if (profileId is null)
        {
            return null;
        }

        foreach (var profile in _host.Settings.Current.Profiles)
        {
            if (string.Equals(profile.Id, profileId, StringComparison.Ordinal))
            {
                return profile.Name;
            }
        }

        return null;
    }
}

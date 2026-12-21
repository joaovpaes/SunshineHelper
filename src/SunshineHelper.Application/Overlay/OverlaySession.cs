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
    private static readonly TimeSpan _frontTraceLength = TimeSpan.FromSeconds(6);
    private static readonly TimeSpan _frontTraceStep = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan _statusInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan _shortcutDelay = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan _windowsInterval = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan _playniteQuietInterval = TimeSpan.FromMilliseconds(250);

    /// <summary>A frame this late is logged: the controller presses of 250 ms or more arrive together.</summary>
    private static readonly TimeSpan _slowFrame = TimeSpan.FromMilliseconds(250);

    private static readonly TimeSpan _slowFrameLogGap = TimeSpan.FromSeconds(5);

    private readonly IOverlayServices _host;
    private readonly HostLog _fireLog;
    private readonly IOverlayDesktop _desktop;
    private readonly IOverlayClock _clock;
    private readonly IOverlayTicker _timer;
    private readonly OverlayFreeze _freeze;
    private readonly OverlayInputGate _input;
    private readonly OverlayFrameTally _frames = new();

    // True while resolution, HDR or FPS are being changed or put back: the frame tally counts those waits apart (PV3).
    private bool _changingDisplay;
    private IOverlaySurface? _window;
    private OverlayModel _model = new();
    private nint _previousForeground;
    private bool _takeFocus;
    private bool _closing;
    private bool _busy;
    private int _streamEndsAtRestore;
    private bool _checkingStatus;
    private TimeSpan _nextStatusCheck;
    private string _statusText = string.Empty;
    private bool _statusIdle;
    private bool _configured;
    private string? _sessionId;
    private string? _note;
    private OverlayNoteKind _noteKind;
    private OverlayScreen _lastScreen;
    private TimeSpan _nextWindowsRefresh;
    private TimeSpan _nextPlayniteQuiet;
    private TimeSpan? _lastTick;
    private TimeSpan _nextSlowFrameLog;
    private bool _refreshingWindows;
    private bool _makingPackage;
    private bool _opening;
    private TaskCompletionSource? _openCancelled;

    /// <summary>The app passes itself, <c>WindowsOverlayDesktop</c> and
    /// <c>DispatcherOverlayClock</c>; the characterization tests pass fakes (ROADMAP PC2a).</summary>
    public OverlaySession(IOverlayServices host, IOverlayDesktop desktop, IOverlayClock clock)
    {
        _host = host;
        _fireLog = new HostLog(host);
        _desktop = desktop;
        _clock = clock;
        _timer = clock.CreateTicker(TimeSpan.FromMilliseconds(16));
        _input = new OverlayInputGate(host, clock);
        _freeze = new OverlayFreeze(host, desktop, clock, () => _window is null && !_closing);
        _timer.Tick += OnTick;
    }

    /// <summary>True while the overlay window is on screen, while it is closing (waiting for the
    /// buttons to be released) or while it waits for the game to freeze before it appears (Q2b): the
    /// combo does not open it again.</summary>
    public bool IsOpen => _window is not null || _closing || _opening;

    /// <summary>A diagnostic package was made from here; the app window shows what was hidden.</summary>
    public event Action<CreatedPackage>? PackageCreated;

    /// <summary>What the overlay shows right now, for the <c>--ui-test</c> mode (ROADMAP TA5b): which
    /// screen, which row, the question and the note. Read-only; nothing in the app depends on it.</summary>
    public OverlayProbe Probe => new(_model.Screen, _model.Selected, _model.Confirming, _note, _noteKind);

    /// <summary>Opens the overlay. Does nothing when it is already open.</summary>
    public void Open()
    {
        if (IsOpen)
        {
            return;
        }

        TimeSpan openStarted = _clock.Elapsed;
        _steps = new StepTimes(() => _clock.Elapsed);
        var settings = _host.Settings.Current.Controller.Overlay;
        _takeFocus = settings.TakeFocus;
        _model = new OverlayModel();
        _busy = false;
        _configured = false;
        _sessionId = null;
        _note = null;
        _noteKind = OverlayNoteKind.None;
        _timeoutNote = null;
        _hidden = false;
        _statusText = Text("Overlay.Status.Streaming");
        _statusIdle = false;
        _nowPlaying = null;
        _game = null;
        _nextGameRead = TimeSpan.Zero;
        _nextRtssRead = TimeSpan.Zero;
        _nextOsdRead = TimeSpan.Zero;
        _nextStatusCheck = TimeSpan.Zero;

        _model.ConfigureShortcuts(new ShortcutsModel(_host.Settings.Current.Shortcuts.Effective()));
        _model.ConfigureControl(new ControlModel(_host.Settings.Current, null));
        _model.ConfigureWindows(new WindowsModel(ListWindows(), new WindowRules(_host.Settings.Current, null)));
        _model.ConfigurePackage();
        if (MarkProblemOn)
        {
            _model.ConfigureMarkProblem();
        }

        if (BackToPlayniteOn)
        {
            _model.ConfigureBackToPlaynite();
        }

        if (CloseGameOn)
        {
            _model.ConfigureCloseGame();
        }

        _endSessionRead = false;
        if (EndSessionOn)
        {
            _model.ConfigureEndSession();
        }

        if (RtssOsdOn)
        {
            _model.ConfigureRtssOsd();
        }

        if (HideCursorOn)
        {
            _model.ConfigureMouse();
        }

        _lastScreen = OverlayScreen.Home;
        _nextWindowsRefresh = TimeSpan.Zero;
        _nextPlayniteQuiet = TimeSpan.Zero;

        // Read before the overlay is on screen: after that, the overlay is the window in front.
        // A game kept paused while another window is in front (A on the Windows screen) is
        // already frozen: the overlay does not pause the window in front now on top of it.
        bool holding = _freeze.BeginOpen(settings.PauseGame || FreezeFirstOn);
        // D-OVERLAY-ADMIN-SEM-PAUSA: the game in front is read also without the pause, when the overlay
        // takes the focus: over a program that runs as administrator the app's own request only fails
        // (~400 ms), so the task must be asked at once. Everything that pauses is still guarded by _freeze.Requested.
        ForegroundWindow pauseTarget = _freeze.Requested || _takeFocus ? _host.GetGameForeground() : ForegroundWindow.Nothing;

        int frontBefore = _desktop.GetForegroundProcessId();
        _previousForeground = _takeFocus ? _desktop.GetForeground() : 0;
        _steps.Mark("prepare");

        if (_freeze.Requested && FreezeFirstOn)
        {
            if (AppForOneRun(pauseTarget) is { } app)
            {
                OpenWithOneRun(openStarted, pauseTarget, frontBefore, app);
                return;
            }

            if (UnlocksBeforeFreeze(pauseTarget))
            {
                _desktop.UnlockFocus();
                _steps.Mark("unlock");
            }

            _opening = true;
            _openCancelled = new TaskCompletionSource();
            FreezeThenShowAsync(openStarted, pauseTarget, frontBefore).Observe(_fireLog, "overlay", "freeze then show");
            return;
        }

        Show(openStarted, holding, pauseTarget, frontBefore, early: null);
    }

    /// <summary>Puts the window on screen and starts what follows. <paramref name="early"/> is set
    /// when the game was frozen before this (<see cref="FreezeThenShowAsync"/>), and then the pause
    /// is not asked for again.</summary>
    private void Show(TimeSpan openStarted, bool holding, ForegroundWindow pauseTarget, int frontBefore, EarlyFreeze? early, OneRun? oneRun = null)
    {
        if (early is not null)
        {
            _steps?.Mark("freeze");
        }

        // D-OVERLAY-ABRIR-ADMIN: which program is in front right after the game was frozen.
        int frontAtShow = early is not null ? _desktop.GetForegroundProcessId() : frontBefore;
        _window = _desktop.CreateSurface(_host.GameNames.Display, CoverFor(early));
        _windowWarm = true;
        _steps?.Mark("create");
        _hidden = oneRun is not null;
        if (_hidden)
        {
            _window.OpenHidden();
        }
        else
        {
            _window.Open(_takeFocus);
        }

        _steps?.Mark("show");
        ForegroundWindow? elevatedFront = null;
        string focus = "off";
        if (_takeFocus && oneRun is null)
        {
            // Over a program that runs as administrator every request of the app fails, after ~400 ms
            // of tries (D-OVERLAY-ABRIR-ADMIN): ask the task at once instead. The game was read
            // before the window opened (pauseTarget); it is still the one in front.
            bool overAdministrator = OverlayFrontService.NeedsTask(_host.OverlayFront.Classify(pauseTarget));
            var outcome = overAdministrator && _desktop.GetForeground() != _window.Handle
                ? FocusOutcome.Refused
                : _desktop.Focus(_window.Handle);
            focus = FocusToken(outcome);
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
                TraceFrontAsync("after the focus was refused").Observe(_fireLog, "overlay", "trace front");
            }
            else
            {
                _host.Log(DiagnosticLevel.Info, "overlay", "took the focus (" + FocusText(outcome) + "); a game that reads the controller in the background may still get the buttons");
            }

            _steps?.Mark("focus");
        }

        _input.Start();
        _host.Log(DiagnosticLevel.Info, "overlay", "opened");
        if (_host.PlayniteQuiet is { } quiet)
        {
            quiet.Begin();
            QuietPlaynite("overlay opened");
        }

        Render();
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
            RevealAfterOneRunAsync(_window, pauseTarget, _desktop.ProgramName(frontBefore), openStarted, openMs, oneRun).Observe(_fireLog, "overlay", "reveal after one run");
            return;
        }

        if (_takeFocus && FreezeFirstOn)
        {
            ConfirmFocusAsync(_window).Observe(_fireLog, "overlay", "confirm focus");
        }

        var pauseReport = new TaskCompletionSource<string>();
        if (!_freeze.Requested)
        {
            pauseReport.SetResult(holding ? "kept-from-before" : "off");
        }

        if (early is not null)
        {
            LogOpenReportAsync(_window, focus, _desktop.ProgramName(frontBefore), early.Report, openMs, early.Freeze).Observe(_fireLog, "overlay", "log open report");
            AfterFreezeFirstAsync(early).Observe(_fireLog, "overlay", "after freeze first");
            if (elevatedFront is not null)
            {
                TakeFrontThroughTaskAsync(elevatedFront, "when it opened").Observe(_fireLog, "overlay", "take front through task");
            }

            return;
        }

        LogOpenReportAsync(_window, focus, _desktop.ProgramName(frontBefore), pauseReport.Task, openMs).Observe(_fireLog, "overlay", "log open report");

        if (_freeze.Requested || elevatedFront is not null)
        {
            AfterOpenAsync(_freeze.Requested, pauseTarget, elevatedFront, pauseReport).Observe(_fireLog, "overlay", "after open");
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
                    !ReferenceEquals(_window, window)),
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

    /// <summary>What follows the opening, in this order (ADR 0017, section 7): the pause first, so a
    /// button pressed meanwhile does not reach the frozen game, then the front through the task. The
    /// task never runs twice at once, so the second request waits for the first.</summary>
    private async Task AfterOpenAsync(bool pause, ForegroundWindow pauseTarget, ForegroundWindow? elevatedFront, TaskCompletionSource<string> pauseReport)
    {
        if (pause)
        {
            await PauseGameAsync(pauseTarget, pauseReport);
        }

        if (elevatedFront is not null)
        {
            await TakeFrontThroughTaskAsync(elevatedFront, "when it opened");
        }
    }

    /// <summary>Asks the administrator task to bring the overlay over <paramref name="front"/>. Does
    /// nothing when the overlay closed meanwhile; the service logs how it went.</summary>
    private async Task TakeFrontThroughTaskAsync(ForegroundWindow front, string moment)
    {
        if (_window is null)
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

        if (_window is null)
        {
            return;
        }

        _timer.Stop();
        if (_frames.Describe() is { } frames)
        {
            _host.Log(DiagnosticLevel.Info, "overlay", DiagnosticEvents.OverlayFrames, frames);
        }

        // A recording in progress ends without saving, and the watcher's combos work again.
        _model.Control?.AbortRecording();
        ShowControlNotice();
        _input.ReleaseSuspension();

        var window = _window;
        _window = null;
        window.Close();

        nint previous = _previousForeground;
        bool takeFocus = _takeFocus;
        _previousForeground = 0;

        _closing = true;
        try
        {
            // The button that closed the overlay (B, A on a shortcut, the combo) is still down:
            // the game stays paused, and without the focus, until it is up, or it reads it as a
            // press of its own.
            await _input.WaitForReleaseAsync();

            await _freeze.ResumeOnCloseAsync();

            if (takeFocus && previous != 0)
            {
                // Not on this thread: it is drawing the way out, and Windows may take long to answer.
                var outcome = await _desktop.FocusAsync(previous);
                _host.Log(
                    DiagnosticLevel.Info,
                    "overlay",
                    outcome == FocusOutcome.Refused
                        ? "closed; Windows did not give the focus back to the window that had it"
                        : "gave the focus back to the game (" + FocusText(outcome) + ")");
            }
        }
        finally
        {
            _input.Stop();
            _closing = false;
        }

        // After the focus went back: Playnite in front takes the controller again (D-OVERLAY-PLAYNITE-ENTRADA).
        _host.PlayniteQuiet?.Release();
        _host.Log(DiagnosticLevel.Info, "overlay", "closed");
        TraceFrontAsync("after the overlay closed").Observe(_fireLog, "overlay", "trace front");
    }

    /// <summary>
    /// Logs every program that passes in front for 6 s, sampled each 100 ms: evidence for
    /// D-MUSICA-TELA (Playnite starts its music again when its window is activated). The name is
    /// only read again when the process in front changes (P13).
    /// </summary>
    private async Task TraceFrontAsync(string moment)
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

    /// <summary>Pauses the game that was in front when the overlay opened; draws the screen again
    /// when it ended with the overlay still open.</summary>
    private async Task PauseGameAsync(ForegroundWindow target, TaskCompletionSource<string> report)
    {
        await _freeze.PauseAsync(target, report);

        if (_window is not null)
        {
            Render();
        }
    }

    /// <summary>The 10-minute limit of the pause, checked once a second while the overlay is open.</summary>
    private async Task CheckPauseLimitAsync()
    {
        if (await _freeze.CheckLimitAsync() && _window is not null)
        {
            _note = Text("Overlay.PauseExpired");
            _noteKind = OverlayNoteKind.Info;
        }
    }

    private void OnTick()
    {
        if (_window is null || !_input.Started)
        {
            return;
        }

        var now = _clock.Elapsed;
        NoteSlowFrame(now);
        _frames.Tick(now, _model.Screen, _changingDisplay);
        if (now >= _nextPlayniteQuiet)
        {
            // Playnite takes itself for active again after its own windows (a progress window, a
            // change of the screen): repeated while the overlay is open (D-OVERLAY-PLAYNITE-ENTRADA).
            _nextPlayniteQuiet = now + _playniteQuietInterval;
            _host.PlayniteQuiet?.Keep();
        }

        var held = _input.Read(now);
        if (_hidden)
        {
            // Nothing to see yet: a button pressed now is not a choice in the overlay.
            _input.Rearm(held);
            return;
        }

        bool changed = false;
        if (_model.ControlSuspendsCombos)
        {
            // A recording owns the buttons: nothing is a press, and what is held now must not
            // count as one when the recording is over.
            _input.Rearm(held);
            if (!_busy)
            {
                var request = _model.FeedControl(_input.Sample(held));
                changed = AfterControl(request);
            }
        }
        else
        {
            foreach (var press in _input.Presses(held, now))
            {
                if (_busy)
                {
                    continue;
                }

                var request = _model.Handle(press);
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
                        if (_model.PendingWindow is { } chosen)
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
                        if (_model.PendingShortcut is { } shortcut)
                        {
                            SendShortcutAsync(shortcut).Observe(_fireLog, "overlay", "send shortcut");
                        }

                        return;
                    default:
                        break;
                }

                _input.SyncSuspension(_model.ControlSuspendsCombos);
                ShowControlNotice();
                ShowSaveRefusal();
                changed = true;
            }
        }

        if (_model.Screen != _lastScreen)
        {
            _lastScreen = _model.Screen;
            if (_model.Screen == OverlayScreen.Windows)
            {
                RefreshWindowsAsync().Observe(_fireLog, "overlay", "refresh windows");
            }
        }
        else if (_model.Screen == OverlayScreen.Windows && now >= _nextWindowsRefresh && !_refreshingWindows && !_busy)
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
            Render();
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
                string.Create(System.Globalization.CultureInfo.InvariantCulture, $"slow frame: {late} ms since the last one (screen {_model.Screen}); the controller is read in between"));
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
            if (_window is null)
            {
                return;
            }

            if (_model.Restored)
            {
                // The session is gone on purpose; only the end of the stream closes the overlay now.
                if (_host.StreamEndCount != _streamEndsAtRestore)
                {
                    Close();
                    return;
                }

                _statusText = Text("Overlay.Status.Restored");
                _statusIdle = true;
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

                _model.Control?.Update(_host.Settings.Current, status.Active?.ProfileId ?? status.ProfileId);
                _statusText = StatusText(status);
                _statusIdle = false;
            }

            Render();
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
        _model.Configure(
            new ProfilesModel(settings.Profiles, client, active.ProfileId, deviceProfile),
            new AdjustModel(active, settings.Profiles, client, _desktop.ScreenResolutions()));
        OfferNewProfile(settings);
    }

    /// <summary>After a reading fed to a recording: keeps the watcher's combos suspended (or not)
    /// as the recording needs, starts a save when one is asked for and shows how it ended. True
    /// when what is on screen must be drawn again.</summary>
    private bool AfterControl(OverlayRequest request)
    {
        _input.SyncSuspension(_model.ControlSuspendsCombos);
        if (request == OverlayRequest.SaveControl)
        {
            SaveControlAsync().Observe(_fireLog, "overlay", "save control");
        }

        ShowControlNotice();

        return _input.RecordingChanged(_model.Control);
    }

    private void ShowControlNotice()
    {
        var notice = _model.Control?.TakeNotice() ?? ControlNotice.None;
        if (notice == ControlNotice.None)
        {
            return;
        }

        _note = Text("Overlay.Control.Notice." + notice);
        _noteKind = notice is ControlNotice.Cancelled or ControlNotice.Aborted ? OverlayNoteKind.Info : OverlayNoteKind.Warn;
        _host.Log(DiagnosticLevel.Info, "overlay", "combo recording ended without saving: " + notice);
    }

    private async Task SaveControlAsync()
    {
        var edit = _model.Control?.PendingEdit;
        string log = _model.Control?.PendingEditLog ?? "settings";
        if (edit is null)
        {
            _model.ControlSaveFinished(succeeded: false);
            return;
        }

        _busy = true;
        _note = Text("Overlay.Control.Saving");
        _noteKind = OverlayNoteKind.Info;
        Render();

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

        _busy = false;
        _model.ControlSaveFinished(succeeded: error is null);
        if (error is null)
        {
            _note = Text("Overlay.Control.Saved");
            _noteKind = OverlayNoteKind.Ok;
            _host.Log(DiagnosticLevel.Info, "overlay", "controller settings saved: " + log);
        }
        else
        {
            _note = Fill("Overlay.Control.SaveFailed", Text(cause));
            _noteKind = OverlayNoteKind.Warn;
            _host.Log(DiagnosticLevel.Warning, "overlay", "controller settings not saved (" + log + "): " + error);
        }

        _model.Control?.Update(_host.Settings.Current, _model.Control.ProfileId);
        if (_window is not null)
        {
            Render();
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
            if (_window is null || _model.Windows is not { } windows)
            {
                return;
            }

            windows.Update(list, rules);
            Render();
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
        _busy = true;

        bool toPausedGame = _host.Pause.IsPausedGame(chosen.Process);
        if (toPausedGame)
        {
            // A frozen game cannot take the focus. The A that chose it is still down: the game
            // stays frozen until it is up, or it reads it as a press of its own.
            await _input.WaitForReleaseAsync();
            await _freeze.ReleaseAsync("the game is brought to the front");
        }

        if (_window is null)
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
            _busy = false;
            _model.Windows?.ActionFinished();
            _note = Text("Overlay.Windows.FocusRefused");
            _noteKind = OverlayNoteKind.Warn;
            Render();
            return;
        }

        _host.Log(DiagnosticLevel.Info, "windows", "brought '" + name + "' to the front (" + FocusText(outcome) + restoredText + ")");

        if (!toPausedGame && _host.Pause.IsPaused)
        {
            _freeze.Hold(name);
        }

        _previousForeground = 0;
        _busy = false;
        await CloseAsync();
    }

    /// <summary>X or Y on the Windows screen, after the confirmation. A paused game runs again
    /// first: a frozen program does not answer a request to close.</summary>
    private async Task RunWindowActionAsync(OverlayRequest request)
    {
        var windows = _model.Windows;
        if (windows?.Target is not { } target)
        {
            windows?.ActionFinished();
            return;
        }

        bool close = request == OverlayRequest.CloseWindow;
        _busy = true;
        _note = Text(close ? "Overlay.Windows.Closing" : "Overlay.Windows.Ending");
        _noteKind = OverlayNoteKind.Info;
        Render();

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

        _busy = false;
        windows.ActionFinished();
        if (outcome is { } done)
        {
            string program = done.ProcessName ?? "?";
            _note = done.Status == WindowActionStatus.Blocked
                ? Text("Overlay.Windows.Block." + done.Block)
                : Fill("Overlay.Windows.Result." + done.Status, program);
            _noteKind = done.Status switch
            {
                WindowActionStatus.Requested or WindowActionStatus.Ended => OverlayNoteKind.Ok,
                WindowActionStatus.Gone => OverlayNoteKind.Info,
                _ => OverlayNoteKind.Warn,
            };
        }
        else
        {
            _note = Text("Overlay.Windows.Error");
            _noteKind = OverlayNoteKind.Warn;
        }

        if (_window is not null)
        {
            Render();
            await RefreshWindowsAsync();
        }
    }

    /// <summary>X on the Adjust screen did nothing: says why, in the note line.</summary>
    private void ShowSaveRefusal()
    {
        var refusal = _model.Adjust?.TakeRefusal() ?? AdjustSaveBlock.None;
        if (refusal == AdjustSaveBlock.None)
        {
            return;
        }

        _note = Text("Overlay.Adjust.Block." + refusal);
        _noteKind = OverlayNoteKind.Info;
    }

    /// <summary>
    /// A on the "Save to profile?" question (docs/adr/0023-salvar-no-perfil-pelo-overlay.md). The
    /// profile is read again from the settings at the moment of saving, so one edited from the app
    /// in the meantime is not overwritten with old values; the session itself is not touched.
    /// </summary>
    private async Task SaveToProfileAsync()
    {
        if (_model.Adjust is not { } adjust || adjust.Active.ProfileId is not { } profileId)
        {
            return;
        }

        var edit = new ProfileSaveEdit(profileId, adjust.Client, adjust.Active.Environment);
        _busy = true;
        _note = Text("Overlay.Adjust.Saving");
        _noteKind = OverlayNoteKind.Info;
        Render();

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

        _busy = false;
        string profileName = edit.Plan?.Profile.Name ?? profileId;
        if (error is not null)
        {
            _note = Fill("Overlay.Adjust.SaveFailed", Text(cause));
            _noteKind = OverlayNoteKind.Warn;
            _host.Log(DiagnosticLevel.Warning, "overlay", "adjust: not saved to profile '" + profileName + "': " + error);
        }
        else if (edit.Outcome == ProfileSaveOutcome.Saved)
        {
            _model.ProfileSaved(_host.Settings.Current.Profiles);
            _note = Fill("Overlay.Adjust.Saved", profileName);
            _noteKind = OverlayNoteKind.Ok;
            _host.Log(DiagnosticLevel.Info, "overlay", "adjust: saved to profile '" + profileName + "': " + edit.Describe());
        }
        else if (edit.Outcome == ProfileSaveOutcome.ProfileGone)
        {
            _note = Text("Overlay.Adjust.SaveGone");
            _noteKind = OverlayNoteKind.Warn;
            _host.Log(DiagnosticLevel.Warning, "overlay", "adjust: not saved: the profile is gone from the settings");
        }
        else
        {
            // Somebody saved the same values meanwhile: nothing was written.
            _model.ProfileSaved(_host.Settings.Current.Profiles);
            _note = Text("Overlay.Adjust.SaveNothing");
            _noteKind = OverlayNoteKind.Info;
            _host.Log(DiagnosticLevel.Info, "overlay", "adjust: nothing to save, the profile already asks for these values");
        }

        if (_window is not null)
        {
            Render();
        }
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
    private async Task FollowFrontAfterChangeAsync(int frontBefore)
    {
        try
        {
            string before = _desktop.ProgramName(frontBefore);
            await _clock.Delay(TimeSpan.FromSeconds(1));
            string oneSecond = _desktop.ProgramName(_desktop.GetForegroundProcessId());
            await TakeFrontBackAsync("after the change");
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

    /// <summary>Tells Playnite, off the UI thread, that it is not the active program
    /// (D-OVERLAY-PLAYNITE-ENTRADA): a change of the screen gives it the controller back behind the
    /// overlay. Does nothing once the overlay closed (the service knows).</summary>
    private void QuietPlaynite(string moment)
    {
        if (_host.PlayniteQuiet is not { } quiet)
        {
            return;
        }

        Task.Run(() => quiet.Quiet(moment)).Observe(_fireLog, "overlay", "quiet Playnite");
    }

    /// <summary>Asks for the front again for the open overlay when another program took it.
    /// Says how it went: <c>ok</c> (nothing to do), <c>retaken</c>, <c>refused</c>, <c>off</c>.</summary>
    private async Task<string> TakeFrontBackAsync(string when)
    {
        if (_window is not { } window || !_takeFocus)
        {
            return "off";
        }

        if (_desktop.GetForeground() == window.Handle)
        {
            return "ok";
        }

        // Over an administrator game the app's own request always fails, after ~0.3 s of tries on the
        // drawing thread, in the middle of the slide in (D-OVERLAY-TRAVADA-ABERTURA): as at the opening,
        // go straight to the task.
        ForegroundWindow front = _host.OverlayFront.Classify(_host.GetGameForeground());
        bool overAdministrator = OverlayFrontService.NeedsTask(front);
        var outcome = overAdministrator ? FocusOutcome.Refused : _desktop.Focus(window.Handle);
        if (outcome != FocusOutcome.Refused)
        {
            _host.Log(DiagnosticLevel.Info, "overlay", "took the front back " + when + " (" + FocusText(outcome) + ")");
            return "retaken";
        }

        if (overAdministrator)
        {
            await TakeFrontThroughTaskAsync(front, when);
        }
        else
        {
            _host.Log(DiagnosticLevel.Info, "overlay", "Windows did not give the front back to the overlay " + when);
        }

        return "refused";
    }

    private async Task ApplyChangeAsync()
    {
        var change = _model.PendingChange;
        if (change is null || _sessionId is null)
        {
            _model.ChangeFinished(succeeded: false);
            return;
        }

        _busy = true;
        _note = Text("Overlay.Applying");
        _noteKind = OverlayNoteKind.Info;
        Render();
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

        _busy = false;
        bool succeeded = result is { Status: SessionChangeStatus.Changed };
        _model.ChangeFinished(succeeded);
        // A frozen game cannot redraw at a new resolution: it stays at the old size and the rest of
        // the screen would show what is under it (D-OVERLAY-RESOLUCAO-CONGELADO). Judged by the screen
        // itself, so a resolution the driver refused covers nothing.
        if (gameFrozen && _desktop.CurrentResolution() != screenBefore)
        {
            _window?.CoverBehind();
            _host.Log(DiagnosticLevel.Info, "overlay", "the resolution changed with the game frozen: covering what is behind the overlay");
        }

        QuietPlaynite("after the change");
        FollowFrontAfterChangeAsync(frontBefore).Observe(_fireLog, "overlay", "follow front after change");
        TraceFrontAsync("after the change").Observe(_fireLog, "overlay", "trace front");

        string profileText = change.ProfileId ?? "-";
        if (result is { Status: SessionChangeStatus.Changed } done)
        {
            if (done.Notices.Count == 0)
            {
                _note = Text("Overlay.Applied");
                _noteKind = OverlayNoteKind.Ok;
                _host.Log(DiagnosticLevel.Info, "overlay", "change: done, profile '" + profileText + "'");
            }
            else
            {
                string problems = string.Join(" ", done.Problems);
                _note = Fill("Overlay.AppliedWithWarnings", UserNotice.Join(done.Notices, Text));
                _noteKind = OverlayNoteKind.Warn;
                _host.Log(DiagnosticLevel.Warning, "overlay", "change: done with warnings, profile '" + profileText + "': " + problems);
            }
        }
        else
        {
            string reason = error ?? result?.ErrorMessage ?? string.Empty;
            _note = Text("Overlay.ChangeFailed");
            _noteKind = OverlayNoteKind.Warn;
            _host.Log(DiagnosticLevel.Warning, "overlay", "change: " + reason);
        }

        if (_window is not null)
        {
            Render();
        }
    }

    private static string FocusToken(FocusOutcome outcome) => outcome switch
    {
        FocusOutcome.AlreadyInFront => "already-in-front",
        FocusOutcome.Direct => "direct",
        FocusOutcome.AfterInput => "after-input",
        FocusOutcome.AttachedInput => "attached-input",
        FocusOutcome.Delayed => "delayed",
        _ => "refused",
    };

    private static string FocusText(FocusOutcome outcome) => outcome switch
    {
        FocusOutcome.AlreadyInFront => "it was already in front",
        FocusOutcome.Direct => "first request",
        FocusOutcome.AfterInput => "after an unassigned key press",
        FocusOutcome.AttachedInput => "after joining the input of the window in front",
        FocusOutcome.Delayed => "a moment after the request",
        _ => "refused",
    };

    /// <summary>Closes the overlay so the focus goes back to the game, waits a moment for Windows
    /// to finish moving it, and only then sends the keys (they go to whatever is in front).</summary>
    private async Task SendShortcutAsync(KeyShortcut shortcut)
    {
        string name = ShortcutNames.Of(shortcut, Text);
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
        _busy = true;
        _note = Text("Overlay.Restoring");
        _noteKind = OverlayNoteKind.Info;
        Render();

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

        _busy = false;
        if (error is null)
        {
            _model.MarkRestored();
            _statusText = Text("Overlay.Status.Restored");
            _statusIdle = true;
            _note = Text("Overlay.Restored");
            _noteKind = OverlayNoteKind.Ok;
            _host.Log(DiagnosticLevel.Info, "overlay", "restore now: done");
        }
        else
        {
            _note = Text("Overlay.RestoreFailed");
            _noteKind = OverlayNoteKind.Warn;
            _host.Log(DiagnosticLevel.Warning, "overlay", "restore now: " + error);
        }

        if (_window is not null)
        {
            Render();
        }
    }

    private string StatusText(SessionStatus status)
    {
        string? profile = ProfileName(status.Active?.ProfileId ?? status.ProfileId);

        string text;
        if (status.ClientName is { Length: > 0 } client && profile is not null)
        {
            text = Fill("Overlay.Status.ClientAndProfile", client, profile);
        }
        else
        {
            text = profile is not null
                ? Fill("Overlay.Status.Profile", profile)
                : Text("Overlay.Status.Streaming");
        }

        if (status.Active is { Adjusted: true })
        {
            text += " · " + Text("Overlay.Status.Adjusted");
        }

        return _host.Pause.IsPaused ? text + " · " + Text("Overlay.Status.GamePaused") : text;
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

    private void Render()
    {
        _window?.Render(
            _model,
            new OverlayView(_statusText, _statusIdle, _note, _noteKind, _busy, _host.Pause.IsPaused, _host.PlayniteMuted, _nowPlaying, _host.Pause.FrozenProcess));
    }

    /// <summary>A text with its <c>{0}</c> and <c>{1}</c> filled in.</summary>
    private string Fill(string key, string first, string second = "") =>
        Text(key)
            .Replace("{0}", first, StringComparison.Ordinal)
            .Replace("{1}", second, StringComparison.Ordinal);

    private string Text(string key) => _desktop.Text(key);

    /// <summary>Lets <see cref="SafeFire"/> write through the overlay host's own log.</summary>
    private sealed class HostLog(IOverlayServices host) : IDiagnosticLog
    {
        public void Write(DiagnosticLevel level, string area, string message) => host.Log(level, area, message);
    }
}

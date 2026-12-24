using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Diagnostics;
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
    private static readonly TimeSpan _shortcutDelay = TimeSpan.FromMilliseconds(250);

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
    private readonly OverlayWarmUp _warmUp;
    private readonly OverlayOpening _opening;
    private readonly OverlaySessionChanges _changes;
    private readonly OverlayProfileSaving _profiles;
    private readonly OverlayFeatureRows _features;
    private readonly OverlayStatusWatch _watch;
    private readonly OverlayWindowsTab _windows;
    private readonly OverlayControlTab _control;
    private readonly OverlayFrameTally _frames = new();

    private bool _closing;
    private TimeSpan? _lastTick;
    private TimeSpan _nextSlowFrameLog;
    private bool _makingPackage;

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
        _warmUp = new OverlayWarmUp(host, desktop, clock, _screen);
        _opening = new OverlayOpening(host, desktop, clock, _fireLog, _screen, _focus, _freeze, _input, _warmUp, StartTicking, NoteScreen);
        _changes = new OverlaySessionChanges(host, desktop, _fireLog, _screen, _focus);
        _profiles = new OverlayProfileSaving(host, _screen, _changes);
        _features = new OverlayFeatureRows(host, clock, _screen);
        _watch = new OverlayStatusWatch(host, desktop, clock, _fireLog, _screen, _freeze, _changes, _features, Close);
        _windows = new OverlayWindowsTab(host, desktop, clock, _fireLog, _screen, _input, _freeze, _focus, CloseAsync);
        _control = new OverlayControlTab(host, _fireLog, _screen, _input);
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
        if (MarkProblemOn)
        {
            _screen.Model.ConfigureMarkProblem();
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
    public void Close() => _ = CloseAsync();

    /// <summary>Closes the overlay, lets a paused game run again and, when the overlay took the
    /// focus, gives it back, in that order (docs/adr/0019-pausar-o-jogo-e-combos-menos-intrusivos.md,
    /// section 2): a frozen game cannot take the focus or the keys of a shortcut.</summary>
    public async Task CloseAsync()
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
                        _changes.RestoreNowAsync().Observe(_fireLog, "overlay", "restore now");
                        break;
                    case OverlayRequest.ApplyChange:
                        _changes.ApplyAsync().Observe(_fireLog, "overlay", "apply change");
                        break;
                    case OverlayRequest.SaveControl:
                        _control.SaveAsync().Observe(_fireLog, "overlay", "save control");
                        break;
                    case OverlayRequest.SaveProfile:
                        _profiles.SaveAsync().Observe(_fireLog, "overlay", "save to profile");
                        break;
                    case OverlayRequest.CreateProfile:
                        _profiles.CreateAsync().Observe(_fireLog, "overlay", "create profile");
                        break;
                    case OverlayRequest.ToggleRtssOsd:
                        _features.ToggleRtssOsdAsync().Observe(_fireLog, "overlay", "toggle RTSS statistics");
                        break;
                    case OverlayRequest.ToggleMouse:
                        _features.ToggleMouseAsync().Observe(_fireLog, "overlay", "toggle mouse pointer");
                        break;
                    case OverlayRequest.OpenRtss:
                        _features.OpenRtssAsync().Observe(_fireLog, "overlay", "open RTSS");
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
                            _windows.BringToFrontAsync(chosen).Observe(_fireLog, "overlay", "bring window to front");
                        }

                        return;
                    case OverlayRequest.BackToPlaynite:
                        _windows.BackToPlayniteAsync().Observe(_fireLog, "overlay", "back to Playnite");
                        return;
                    case OverlayRequest.CloseGame:
                        CloseGameAsync().Observe(_fireLog, "overlay", "close the game");
                        return;
                    case OverlayRequest.EndSession:
                        EndSessionAsync().Observe(_fireLog, "overlay", "end session");
                        return;
                    case OverlayRequest.CloseWindow:
                    case OverlayRequest.EndWindow:
                        _windows.RunActionAsync(request).Observe(_fireLog, "overlay", "run window action");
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
}

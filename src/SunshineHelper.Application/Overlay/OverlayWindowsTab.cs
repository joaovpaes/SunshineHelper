using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// The Windows tab (docs/adr/0021-tela-janelas-do-overlay.md) and "Back to Playnite" (ROADMAP REF2f): the list of the
/// windows, bringing one to the front, closing or ending it. It moved out of <see cref="OverlaySession"/> without
/// changing what it does; the order of the calls and the log lines are the same. Everything here runs on the overlay's
/// thread.
/// </summary>
internal sealed class OverlayWindowsTab
{
    private static readonly TimeSpan _interval = TimeSpan.FromSeconds(2);

    private readonly IOverlayServices _host;
    private readonly IOverlayDesktop _desktop;
    private readonly IOverlayClock _clock;
    private readonly OverlayHostLog _log;
    private readonly OverlayPresenter _screen;
    private readonly OverlayInputGate _input;
    private readonly OverlayFreeze _freeze;
    private readonly OverlayFocus _focus;
    private readonly Func<Task> _close;
    private OverlayScreen _lastScreen;
    private TimeSpan _nextRefresh;
    private bool _refreshing;

    /// <param name="host">The app's services.</param>
    /// <param name="desktop">Restores a minimized window and asks for the focus for it.</param>
    /// <param name="clock">The time.</param>
    /// <param name="log">Where an error nobody waits for goes.</param>
    /// <param name="screen">What the overlay shows.</param>
    /// <param name="input">The controller: the A that chose a window has to be up before a frozen game runs.</param>
    /// <param name="freeze">The pause of the game.</param>
    /// <param name="focus">Told that nobody gets the focus back when another window was brought to the front.</param>
    /// <param name="close">Closes the overlay; ends when it is closed.</param>
    public OverlayWindowsTab(
        IOverlayServices host,
        IOverlayDesktop desktop,
        IOverlayClock clock,
        OverlayHostLog log,
        OverlayPresenter screen,
        OverlayInputGate input,
        OverlayFreeze freeze,
        OverlayFocus focus,
        Func<Task> close)
    {
        _host = host;
        _desktop = desktop;
        _clock = clock;
        _log = log;
        _screen = screen;
        _input = input;
        _freeze = freeze;
        _focus = focus;
        _close = close;
    }

    /// <summary>A new opening, on the home screen. A reading still under way is not forgotten.</summary>
    public void Begin()
    {
        _lastScreen = OverlayScreen.Home;
        _nextRefresh = TimeSpan.Zero;
    }

    /// <summary>A frame of the overlay: reads the list on entering the tab and every 2 s while it is on.</summary>
    public void Tick(TimeSpan now)
    {
        if (_screen.Model.Screen != _lastScreen)
        {
            _lastScreen = _screen.Model.Screen;
            if (_screen.Model.Screen == OverlayScreen.Windows)
            {
                RefreshAsync().Observe(_log, "overlay", "refresh windows");
            }
        }
        else if (_screen.Model.Screen == OverlayScreen.Windows && now >= _nextRefresh && !_refreshing && !_screen.Busy)
        {
            RefreshAsync().Observe(_log, "overlay", "refresh windows");
        }
    }

    /// <summary>The windows on the desktop now; empty (with a line in the log) when Windows
    /// refuses to list them.</summary>
    public IReadOnlyList<DesktopWindow> List()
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
    private async Task RefreshAsync()
    {
        if (_refreshing)
        {
            return;
        }

        _refreshing = true;
        try
        {
            WindowRules rules = await _host.WindowActions.ReadRulesAsync(CancellationToken.None);
            var list = List();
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
            _refreshing = false;
            _nextRefresh = _clock.Elapsed + _interval;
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
    public async Task BringToFrontAsync(DesktopWindow chosen)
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

        if (_screen.Window is not { } window)
        {
            // Closed meanwhile (the stream ended).
            return;
        }

        bool restored = _desktop.Restore(chosen.Handle);
        FocusOutcome outcome;
        _focus.GivingFront = true;
        try
        {
            outcome = await _desktop.RequestFocusAsync(chosen.Handle);
        }
        finally
        {
            _focus.GivingFront = false;
        }

        if (!ReferenceEquals(_screen.Window, window))
        {
            // Closed before Windows answered: the game already runs again, and an overlay opened since is not this one's.
            return;
        }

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
        await _close();
    }

    /// <summary>
    /// "Back to Playnite" on the home screen (E19c-1, addendum of 2026-12-11 to
    /// docs/adr/0021-tela-janelas-do-overlay.md).
    /// Playnite, frozen with the game while the overlay is open (Q3b, ADR 0030), runs again and is
    /// brought to the front the same way A on the Windows screen brings a window: the game stays frozen
    /// until it is back in front, 10 minutes pass or the stream ends.
    /// </summary>
    public async Task BackToPlayniteAsync()
    {
        _screen.Busy = true;

        // The A that chose it is still down, and Playnite reads the controller too.
        await _input.WaitForReleaseAsync();

        try
        {
            _ = await _host.Pause.ResumeLauncherAsync("Playnite is brought to the front", CancellationToken.None);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _host.Log(DiagnosticLevel.Warning, "pause", "could not resume the launcher: " + ex.Message);
        }

        if (_screen.Window is null)
        {
            // Closed meanwhile (the stream ended).
            _screen.Busy = false;
            return;
        }

        if (FindLauncherWindow() is not { } playnite)
        {
            _screen.Busy = false;
            _screen.Say(OverlayNoteKind.Warn, "Overlay.BackToPlaynite.NotFound");
            _host.Log(DiagnosticLevel.Warning, "overlay", "back to Playnite: no window of the launcher (Playnite) is open; the overlay stays open");
            _screen.Render();
            return;
        }

        // In the desktop mode Playnite is minimized: the card goes and Windows is hidden again before it is back (ADR 0070).
        if (_host.Live.Current.Desktop)
        {
            await _host.LeaveDesktopModeAsync("the overlay goes back to Playnite", CancellationToken.None);
        }

        await BringToFrontAsync(playnite);
    }

    /// <summary>The first window of a program named in the launcher settings, the one in front first.</summary>
    private DesktopWindow? FindLauncherWindow()
    {
        IReadOnlyList<string> names = _host.Settings.Current.Launcher.ProcessNames;
        foreach (DesktopWindow window in List())
        {
            if (window.Process is { } process && names.Contains(process.Name, StringComparer.OrdinalIgnoreCase))
            {
                return window;
            }
        }

        return null;
    }

    /// <summary>X or Y on the Windows screen, after the confirmation. A paused game runs again
    /// first: a frozen program does not answer a request to close.</summary>
    public async Task RunActionAsync(OverlayRequest request)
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
            await RefreshAsync();
        }
    }
}

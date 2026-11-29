using System.Diagnostics;
using System.Windows.Threading;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Keyboard;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Infrastructure.Display;
using SunshineHelper.Infrastructure.Overlay;

namespace SunshineHelper.App.Services;

/// <summary>
/// Owns the overlay while it is open (docs/adr/0015-overlay-pelo-controle.md, PR F): opens the
/// window when the combo fires, reads the controller to move through it, runs "Restore now",
/// closes it (B, or the stream ending) and gives the focus back to what was in front. Everything
/// here runs on the UI thread. The rules of the menu are in <see cref="OverlayModel"/> and
/// <see cref="GamepadNavigator"/>, tested without a window.
/// </summary>
internal sealed class OverlayHost
{
    private static readonly TimeSpan _statusInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan _shortcutDelay = TimeSpan.FromMilliseconds(250);

    private readonly AppHost _host;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly GamepadNavigator _navigator = new();
    private GamepadPoller? _poller;
    private OverlayWindow? _window;
    private OverlayModel _model = new();
    private nint _previousForeground;
    private bool _pauseRequested;
    private TimeSpan? _pausedSince;
    private bool _takeFocus;
    private bool _closing;
    private bool _busy;
    private bool _checkingStatus;
    private TimeSpan _nextStatusCheck;
    private string _statusText = string.Empty;
    private bool _statusIdle;
    private bool _configured;
    private string? _sessionId;
    private string? _note;
    private OverlayNoteKind _noteKind;

    public OverlayHost(AppHost host)
    {
        _host = host;
        _timer.Tick += (_, _) => OnTick();
    }

    /// <summary>True while the overlay window is on screen, or while it is closing (waiting for the
    /// buttons to be released): the combo does not open it again.</summary>
    public bool IsOpen => _window is not null || _closing;

    /// <summary>Opens the overlay. Does nothing when it is already open.</summary>
    public void Open()
    {
        if (IsOpen)
        {
            return;
        }

        var settings = _host.Settings.Current.Controller.Overlay;
        _takeFocus = settings.TakeFocus;
        _model = new OverlayModel();
        _busy = false;
        _configured = false;
        _sessionId = null;
        _note = null;
        _noteKind = OverlayNoteKind.None;
        _statusText = Text("Overlay.Status.Streaming");
        _statusIdle = false;
        _nextStatusCheck = TimeSpan.Zero;

        _model.ConfigureShortcuts(new ShortcutsModel(_host.Settings.Current.Shortcuts.Effective()));

        // Read before the overlay is on screen: after that, the overlay is the window in front.
        _pauseRequested = settings.PauseGame;
        _pausedSince = null;
        ForegroundWindow pauseTarget = _pauseRequested ? _host.GetGameForeground() : ForegroundWindow.Nothing;

        _previousForeground = _takeFocus ? WindowsForegroundFocus.GetForeground() : 0;
        _window = new OverlayWindow();
        _window.Open(_takeFocus);

        if (_takeFocus)
        {
            var outcome = WindowsForegroundFocus.Focus(_window.Handle);
            if (outcome == FocusOutcome.Refused)
            {
                // Not an error: the overlay works either way, and the game may also get the buttons.
                _host.Log(DiagnosticLevel.Info, "overlay", "opened without the focus: Windows kept the game in front, so the controller buttons may also reach the game");
            }
            else
            {
                _host.Log(DiagnosticLevel.Info, "overlay", "took the focus (" + FocusText(outcome) + "); a game that reads the controller in the background may still get the buttons");
            }
        }

        _poller ??= new GamepadPoller(_host.GamepadReader);
        var now = _clock.Elapsed;
        _navigator.Reset(_poller.Read(now));
        _host.Log(DiagnosticLevel.Info, "overlay", "opened");
        Render();
        _timer.Start();

        if (_pauseRequested)
        {
            _ = PauseGameAsync(pauseTarget);
        }
    }

    /// <summary>Closes the overlay; see <see cref="CloseAsync"/>.</summary>
    public void Close() => _ = CloseAsync();

    /// <summary>Closes the overlay, lets a paused game run again and, when the overlay took the
    /// focus, gives it back, in that order (docs/adr/0019-pausar-o-jogo-e-combos-menos-intrusivos.md,
    /// section 2): a frozen game cannot take the focus or the keys of a shortcut.</summary>
    public async Task CloseAsync()
    {
        if (_window is null)
        {
            return;
        }

        _timer.Stop();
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
            await WaitForButtonsReleasedAsync();

            if (_pauseRequested)
            {
                _pauseRequested = false;
                _pausedSince = null;
                await ResumeGameAsync("overlay closed");
            }

            if (takeFocus && previous != 0)
            {
                var outcome = WindowsForegroundFocus.Focus(previous);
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
            _closing = false;
        }

        _host.Log(DiagnosticLevel.Info, "overlay", "closed");
    }

    private async Task WaitForButtonsReleasedAsync()
    {
        if (_poller is not { } poller)
        {
            return;
        }

        bool released;
        try
        {
            released = await ButtonRelease.WaitAsync(() => poller.Read(_clock.Elapsed), () => _clock.Elapsed, delay => Task.Delay(delay));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _host.Log(DiagnosticLevel.Warning, "overlay", "could not read the controller while closing: " + ex.Message);
            return;
        }

        if (!released)
        {
            _host.Log(DiagnosticLevel.Info, "overlay", "a controller button was still held 3 s after closing; the game runs again anyway, and may get it");
        }
    }

    /// <summary>Pauses the game that was in front when the overlay opened (the service decides
    /// whether it may, and logs why not).</summary>
    private async Task PauseGameAsync(ForegroundWindow target)
    {
        try
        {
            if (await _host.Pause.PauseAsync(target, CancellationToken.None) == PauseResult.Paused)
            {
                _pausedSince = _clock.Elapsed;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _host.Log(DiagnosticLevel.Warning, "pause", "failed: " + ex.Message);
        }

        if (_window is not null)
        {
            Render();
        }
    }

    private async Task ResumeGameAsync(string why)
    {
        try
        {
            await _host.Pause.ResumeAsync(why, CancellationToken.None);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _host.Log(DiagnosticLevel.Warning, "pause", "resume failed: " + ex.Message);
        }
    }

    /// <summary>The 10-minute limit of the pause, checked once a second while the overlay is open.</summary>
    private async Task CheckPauseLimitAsync()
    {
        if (_pausedSince is not { } since || _clock.Elapsed - since < GamePauseService.MaxPause)
        {
            return;
        }

        _pausedSince = null;
        try
        {
            if (await _host.Pause.ResumeIfExpiredAsync(CancellationToken.None) == ResumeResult.Resumed && _window is not null)
            {
                _note = Text("Overlay.PauseExpired");
                _noteKind = OverlayNoteKind.Info;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _host.Log(DiagnosticLevel.Warning, "pause", "resume failed: " + ex.Message);
        }
    }

    private void OnTick()
    {
        if (_window is null || _poller is null)
        {
            return;
        }

        var now = _clock.Elapsed;
        var held = _poller.Read(now);
        bool changed = false;
        foreach (var press in _navigator.Update(held, now))
        {
            if (_busy)
            {
                continue;
            }

            switch (_model.Handle(press))
            {
                case OverlayRequest.Close:
                    Close();
                    return;
                case OverlayRequest.RestoreNow:
                    _ = RestoreNowAsync();
                    break;
                case OverlayRequest.ApplyChange:
                    _ = ApplyChangeAsync();
                    break;
                case OverlayRequest.SendShortcut:
                    if (_model.PendingShortcut is { } shortcut)
                    {
                        _ = SendShortcutAsync(shortcut);
                    }

                    return;
                default:
                    break;
            }

            changed = true;
        }

        if (now >= _nextStatusCheck && !_checkingStatus)
        {
            _nextStatusCheck = now + _statusInterval;
            _ = RefreshStatusAsync();
        }

        if (changed)
        {
            Render();
        }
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
            if (_window is null)
            {
                return;
            }

            if (_model.Restored)
            {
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
            new AdjustModel(active, settings.Profiles, client, WindowsScreenResolutions.List()));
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

        SessionChangeResult? result = null;
        string? error = null;
        try
        {
            result = await _host.ChangeEnvironmentAsync(_sessionId, change, CancellationToken.None);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            error = ex.Message;
        }

        _busy = false;
        bool succeeded = result is { Status: SessionChangeStatus.Changed };
        _model.ChangeFinished(succeeded);

        string profileText = change.ProfileId ?? "-";
        if (result is { Status: SessionChangeStatus.Changed } done)
        {
            if (done.Problems.Count == 0)
            {
                _note = Text("Overlay.Applied");
                _noteKind = OverlayNoteKind.Ok;
                _host.Log(DiagnosticLevel.Info, "overlay", "change: done, profile '" + profileText + "'");
            }
            else
            {
                string problems = string.Join(" ", done.Problems);
                _note = Fill("Overlay.AppliedWithWarnings", problems);
                _noteKind = OverlayNoteKind.Warn;
                _host.Log(DiagnosticLevel.Warning, "overlay", "change: done with warnings, profile '" + profileText + "': " + problems);
            }
        }
        else
        {
            string reason = error ?? result?.ErrorMessage ?? string.Empty;
            _note = Fill("Overlay.ChangeFailed", reason);
            _noteKind = OverlayNoteKind.Warn;
            _host.Log(DiagnosticLevel.Warning, "overlay", "change: " + reason);
        }

        if (_window is not null)
        {
            Render();
        }
    }

    private static string FocusText(FocusOutcome outcome) => outcome switch
    {
        FocusOutcome.AlreadyInFront => "it was already in front",
        FocusOutcome.Direct => "first request",
        FocusOutcome.AfterInput => "after an unassigned key press",
        FocusOutcome.AttachedInput => "after joining the input of the window in front",
        _ => "refused",
    };

    /// <summary>Closes the overlay so the focus goes back to the game, waits a moment for Windows
    /// to finish moving it, and only then sends the keys (they go to whatever is in front).</summary>
    private async Task SendShortcutAsync(KeyShortcut shortcut)
    {
        string name = ShortcutNames.Of(shortcut);
        await CloseAsync();
        await Task.Delay(_shortcutDelay);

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
            _note = Fill("Overlay.RestoreFailed", error);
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
        var active = _model.Adjust?.Active;
        _window?.Render(
            _model,
            new OverlayView(_statusText, _statusIdle, _note, _noteKind, _busy, ProfileName(active?.ProfileId), active?.Adjusted ?? false));
    }

    /// <summary>A text with its <c>{0}</c> and <c>{1}</c> filled in.</summary>
    private static string Fill(string key, string first, string second = "") =>
        Text(key)
            .Replace("{0}", first, StringComparison.Ordinal)
            .Replace("{1}", second, StringComparison.Ordinal);

    private static string Text(string key) =>
        System.Windows.Application.Current.TryFindResource(key) as string ?? key;
}

using System.Diagnostics;
using System.Windows.Threading;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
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
    private bool _takeFocus;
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

    /// <summary>True while the overlay window is on screen: the combo does not open it again.</summary>
    public bool IsOpen => _window is not null;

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
    }

    /// <summary>Closes the overlay and, when it took the focus, gives it back.</summary>
    public void Close()
    {
        if (_window is null)
        {
            return;
        }

        _timer.Stop();
        var window = _window;
        _window = null;
        window.Close();

        if (_takeFocus && _previousForeground != 0)
        {
            var outcome = WindowsForegroundFocus.Focus(_previousForeground);
            _host.Log(
                DiagnosticLevel.Info,
                "overlay",
                outcome == FocusOutcome.Refused
                    ? "closed; Windows did not give the focus back to the window that had it"
                    : "gave the focus back to the game (" + FocusText(outcome) + ")");
        }

        _previousForeground = 0;
        _host.Log(DiagnosticLevel.Info, "overlay", "closed");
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
        Close();
        await Task.Delay(_shortcutDelay);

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

        return status.Active is { Adjusted: true } ? text + " · " + Text("Overlay.Status.Adjusted") : text;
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

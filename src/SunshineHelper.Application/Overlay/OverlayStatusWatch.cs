using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// The look at the session once a second while the overlay is open (ROADMAP REF2e): the line at the top, the card of the
/// home screen (E27a: the open game and for how long the stream has been on), what the Profiles and Adjust screens
/// need, the 10-minute limit of the pause, and closing when the stream is over. It moved out of
/// <see cref="OverlaySession"/> without changing what it does; the order of the calls and the log lines are the same.
/// Everything here runs on the overlay's thread.
/// </summary>
internal sealed class OverlayStatusWatch
{
    private static readonly TimeSpan _statusInterval = TimeSpan.FromSeconds(1);

    /// <summary>Telling a left-over file apart looks at the running programs: never more often than this (P13).</summary>
    private static readonly TimeSpan _gameInterval = TimeSpan.FromSeconds(2);

    private readonly IOverlayServices _host;
    private readonly IOverlayDesktop _desktop;
    private readonly IOverlayClock _clock;
    private readonly OverlayHostLog _log;
    private readonly OverlayPresenter _screen;
    private readonly OverlayFreeze _freeze;
    private readonly OverlaySessionChanges _changes;
    private readonly OverlayFeatureRows _features;
    private readonly Action _close;
    private bool _checkingStatus;
    private TimeSpan _nextStatusCheck;
    private bool _configured;
    private bool _endSessionRead;
    private OverlayGame? _game;
    private TimeSpan _nextGameRead;

    /// <param name="host">The app's services.</param>
    /// <param name="desktop">The resolutions of the screen, for the Adjust screen.</param>
    /// <param name="clock">The time.</param>
    /// <param name="log">Where an error nobody waits for goes.</param>
    /// <param name="screen">What the overlay shows.</param>
    /// <param name="freeze">The pause of the game.</param>
    /// <param name="changes">Told which session this is.</param>
    /// <param name="features">The rows read together with the session.</param>
    /// <param name="close">Closes the overlay: the stream is over.</param>
    public OverlayStatusWatch(
        IOverlayServices host,
        IOverlayDesktop desktop,
        IOverlayClock clock,
        OverlayHostLog log,
        OverlayPresenter screen,
        OverlayFreeze freeze,
        OverlaySessionChanges changes,
        OverlayFeatureRows features,
        Action close)
    {
        _host = host;
        _desktop = desktop;
        _clock = clock;
        _log = log;
        _screen = screen;
        _freeze = freeze;
        _changes = changes;
        _features = features;
        _close = close;
    }

    /// <summary>A new opening: everything is read again at the first frame. A look still under way is not forgotten.</summary>
    public void Begin()
    {
        _configured = false;
        _endSessionRead = false;
        _game = null;
        _nextGameRead = TimeSpan.Zero;
        _nextStatusCheck = TimeSpan.Zero;
    }

    /// <summary>A frame of the overlay: looks at the session when a second went by and the last look ended.</summary>
    public void Tick(TimeSpan now)
    {
        if (now >= _nextStatusCheck && !_checkingStatus)
        {
            _nextStatusCheck = now + _statusInterval;
            RefreshStatusAsync().Observe(_log, "overlay", "refresh status");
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
            await RefreshNowPlayingAsync(status);
            await _features.RefreshRtssAsync(status);
            await RefreshEndSessionAsync();
            await _features.RefreshRtssOsdAsync(status);
            _features.RefreshCursor(status);
            if (_screen.Window is null)
            {
                return;
            }

            if (_screen.Model.Restored)
            {
                // The session is gone on purpose; only the end of the stream closes the overlay now.
                if (_changes.StreamEndedSinceRestore)
                {
                    _close();
                    return;
                }

                _screen.ShowStatus(_screen.Text("Overlay.Status.Restored"), idle: true);
            }
            else if (status.Kind == SessionStatusKind.Idle)
            {
                _close();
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
        _changes.SessionFound(status.SessionId);
        _screen.Model.Configure(
            new ProfilesModel(settings.Profiles, client, active.ProfileId, deviceProfile),
            new AdjustModel(active, settings.Profiles, client, _desktop.ScreenResolutions()));
        _screen.Model.ConfigureNewProfile(settings.DefaultProfileId);
    }

    /// <summary>The 10-minute limit of the pause, checked once a second while the overlay is open.</summary>
    private async Task CheckPauseLimitAsync()
    {
        if (await _freeze.CheckLimitAsync() && _screen.Window is not null)
        {
            _screen.Say(OverlayNoteKind.Info, "Overlay.PauseExpired");
        }
    }

    private async Task RefreshNowPlayingAsync(SessionStatus status)
    {
        if (_clock.Elapsed >= _nextGameRead)
        {
            _nextGameRead = _clock.Elapsed + _gameInterval;
            _game = await _host.CurrentGameAsync();
        }

        OverlayGame? game = _game;
        TimeSpan? streaming = status.Kind == SessionStatusKind.Active && !_screen.Model.Restored && status.Since is { } since
            ? _clock.UtcNow - since
            : null;
        _screen.NowPlaying = game is null && streaming is null ? null : new OverlayNowPlaying(game, streaming);
    }

    /// <summary>Once per opening: the gate lasts as long as the stream.</summary>
    private async Task RefreshEndSessionAsync()
    {
        if (!_endSessionRead)
        {
            _endSessionRead = true;
            _screen.Model.ShowEndSession(await _host.CanEndSessionAsync());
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

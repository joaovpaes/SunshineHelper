using SunshineHelper.Application.Features;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// The card of the home screen (E27a): the open game and for how long the stream has been on,
/// behind the switch <c>overlay.nowPlaying</c>. Looked at with the session, once a second.
/// </summary>
public sealed partial class OverlaySession
{
    /// <summary>Telling a left-over file apart looks at the running programs: never more often than this (P13).</summary>
    private static readonly TimeSpan _gameInterval = TimeSpan.FromSeconds(2);

    private OverlayNowPlaying? _nowPlaying;
    private OverlayGame? _game;
    private TimeSpan _nextGameRead;

    private bool NowPlayingOn => new FeatureFlags(_host.Settings).IsEnabled(FeatureCatalog.NowPlayingKey);

    private async Task RefreshNowPlayingAsync(SessionStatus status)
    {
        if (!NowPlayingOn)
        {
            _nowPlaying = null;
            return;
        }

        if (_clock.Elapsed >= _nextGameRead)
        {
            _nextGameRead = _clock.Elapsed + _gameInterval;
            _game = await _host.CurrentGameAsync();
        }

        OverlayGame? game = _game;
        TimeSpan? streaming = status.Kind == SessionStatusKind.Active && !_model.Restored && status.Since is { } since
            ? _clock.UtcNow - since
            : null;
        _nowPlaying = game is null && streaming is null ? null : new OverlayNowPlaying(game, streaming);
    }
}

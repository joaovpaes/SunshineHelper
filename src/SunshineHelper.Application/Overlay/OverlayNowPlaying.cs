using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Transitions;

namespace SunshineHelper.Application.Overlay;

/// <summary>The open game as the home screen's card shows it (E27a). <paramref name="ImagePath"/> is
/// the reduced cover or icon on this PC, or null when there is none.</summary>
public sealed record OverlayGame(string Name, string Source, string? ImagePath);

/// <summary>What the card of the home screen says: the open game, or none, and for how long the
/// stream has been on (null when it is not).</summary>
public sealed record OverlayNowPlaying(OverlayGame? Game, TimeSpan? Streaming);

/// <summary>Reads the open game for the card: what the Playnite extension wrote, only while the file
/// still means a game is open, with its picture (the cache of the curtain). Data only: shown, never
/// used to decide anything (ADR 0022).</summary>
public sealed class NowPlayingReader(IPlayniteGameReader playniteGame, ICurtainCovers covers, Func<int?> confirmedProcessId)
{
    private readonly Lock _gate = new();
    private (PlayniteGameRecord Record, OverlayGame Game)? _last;

    /// <summary>Off the caller's thread: a cover seen for the first time is decoded and shrunk.</summary>
    public Task<OverlayGame?> ReadAsync() => Task.Run(Read);

    private OverlayGame? Read()
    {
        PlayniteGameRecord? record;
        try
        {
            record = playniteGame.GameIsOpen() ? playniteGame.GameThatMayBeOpen() : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            // Only the card goes without the game, and the next look, seconds later, reads it again: a line each time would fill the log.
            return null;
        }

        if (record is null)
        {
            return null;
        }

        lock (_gate)
        {
            if (_last is { } last && last.Record == record)
            {
                return last.Game;
            }

            CurtainCover cover = covers.Pick(record.Name, record.CoverPath, confirmedProcessId() ?? 0);
            var game = new OverlayGame(record.Name, record.Source, cover.ImagePath);

            // A picture that was not ready in time is asked for again on the next look.
            if (game.ImagePath is not null)
            {
                _last = (record, game);
            }

            return game;
        }
    }
}

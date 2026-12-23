namespace SunshineHelper.Domain.Session;

/// <summary>
/// From what is known and something that happened, what is known next (docs/adr/0069-um-so-dono-do-estado-da-sessao.md).
/// Pure: one method per event, and the only place that says how long a fact lasts. The app calls it through its owner,
/// <c>LiveSessionOwner</c>.
/// </summary>
public static class LiveSessionRule
{
    /// <summary>A stream starts, for the first time or after a pause. The folder and the picture of the last game stay, so
    /// the game that waited is recognized; its name goes (D-CORTINA-SEM-CAPA-RETOMADA, which CE2 fixes here).</summary>
    public static LiveSession StreamStarting(LiveSession session, string device, string profile)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session with
        {
            Stream = new LiveStreamFacts(device, profile),
            Game = session.Game with { Name = null, Source = null, FollowedByPlaynite = null },
        };
    }

    public static LiveSession ProfileApplied(LiveSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session.Stream is { } stream ? session with { Stream = stream with { Applied = true } } : session;
    }

    /// <summary>The game may go on without the stream: whether Playnite follows it is asked again at the next one.</summary>
    public static LiveSession StreamEnded(LiveSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session with { Stream = null, Game = session.Game with { FollowedByPlaynite = null } };
    }

    /// <summary>Playnite's file, read when a stream starts, says whether a game is open.</summary>
    public static LiveSession PlayniteAnswered(LiveSession session, bool gameOpen)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session with { Game = session.Game with { FollowedByPlaynite = gameOpen } };
    }

    /// <summary>Playnite is opening a game. With no stream it is not a game of the session: only that there is one is
    /// kept.</summary>
    /// <param name="session">What is known.</param>
    /// <param name="name">The name the person reads.</param>
    /// <param name="source">The store; empty when Playnite does not say.</param>
    /// <param name="folder">The install folder; empty when Playnite does not say.</param>
    /// <param name="coverPath">The picture; empty when there is none.</param>
    public static LiveSession GameStarting(LiveSession session, string name, string source, string folder, string coverPath)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(coverPath);

        LiveGameFacts followed = session.Game with { FollowedByPlaynite = true };
        return session.Stream is null
            ? session with { Game = followed }
            : session with
            {
                Game = followed with
                {
                    Name = name,
                    Source = Known(source),
                    Folder = Known(folder),
                    Cover = coverPath.Length == 0 ? null : new LiveGameCover(name, coverPath),
                },
            };
    }

    public static LiveSession StartCancelled(LiveSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session with { Game = session.Game with { FollowedByPlaynite = false } };
    }

    /// <summary>Playnite says a game stopped. What was known of it stays: the way back to Playnite still shows it.</summary>
    public static LiveSession GameStopped(LiveSession session, DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session with { Game = session.Game with { FollowedByPlaynite = false, StoppedAt = at } };
    }

    /// <summary>The name of the game that is leaving, from whoever closes it or from Playnite; null when nobody knows
    /// it.</summary>
    public static LiveSession GameNamed(LiveSession session, string? name)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session with { Game = session.Game with { Name = name } };
    }

    private static string? Known(string text) => string.IsNullOrEmpty(text) ? null : text;
}

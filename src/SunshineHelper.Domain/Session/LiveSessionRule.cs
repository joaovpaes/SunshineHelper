using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Domain.Session;

/// <summary>
/// From what is known and something that happened, what is known next (docs/adr/0069-um-so-dono-do-estado-da-sessao.md).
/// Pure: one method per event, and the only place that says how long a fact lasts. The app calls it through its owner,
/// <c>LiveSessionOwner</c>.
/// </summary>
public static class LiveSessionRule
{
    /// <summary>A stream starts, for the first time or after a pause. The folder and the picture of the last game stay, so
    /// the game that waited is recognized; whether it is still the one open, only <see cref="GameStillOpen"/> says.</summary>
    /// <param name="session">What is known.</param>
    /// <param name="device">The device the stream goes to.</param>
    /// <param name="profile">The name of its profile.</param>
    /// <param name="curtain">Whether that profile has the curtain.</param>
    public static LiveSession StreamStarting(LiveSession session, string device, string profile, bool curtain)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session with
        {
            Stream = new LiveStreamFacts(device, profile, curtain),
            Game = session.Game with { Name = null, Source = null, FollowedByPlaynite = null, Window = null },
            Store = null,
            Ending = null,
            Desktop = false,
        };
    }

    public static LiveSession ProfileApplied(LiveSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session.Stream is { } stream ? session with { Stream = stream with { Applied = true } } : session;
    }

    /// <summary>The game may go on without the stream: whether Playnite follows it is asked again at the next one, and nobody
    /// watches its window or the stores meanwhile. An ending that had closed everything is over too; one still at work says so
    /// itself (<see cref="EndingFinished"/>).</summary>
    public static LiveSession StreamEnded(LiveSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session with
        {
            Stream = null,
            Game = session.Game with { FollowedByPlaynite = null, Window = null },
            Store = null,
            Ending = session.Ending is { Stage: EndSessionStage.EndingStream } ? null : session.Ending,
            Desktop = false,
        };
    }

    /// <summary>Playnite's file, read when a stream starts, says whether a game is open.</summary>
    public static LiveSession PlayniteAnswered(LiveSession session, bool gameOpen)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session with { Game = session.Game with { FollowedByPlaynite = gameOpen } };
    }

    /// <summary>The game that Playnite's file names, when a stream starts with one open: the one that waited for the stream, or
    /// another one that started meanwhile (D-CORTINA-SEM-CAPA-RETOMADA).</summary>
    /// <param name="session">What is known.</param>
    /// <param name="name">The name the person reads.</param>
    /// <param name="source">The store; empty when Playnite does not say.</param>
    /// <param name="folder">The install folder; empty when Playnite does not say.</param>
    /// <param name="coverPath">The picture; empty when there is none.</param>
    public static LiveSession GameStillOpen(LiveSession session, string name, string source, string folder, string coverPath)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(coverPath);

        return session with { Game = Told(session.Game, name, source, folder, coverPath) };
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

        return session.Stream is null
            ? session with { Game = session.Game with { FollowedByPlaynite = true } }
            : session with
            {
                Game = Told(session.Game, name, source, folder, coverPath) with { Window = null, CloseRequest = null },
                Desktop = false,
            };
    }

    /// <summary>The desktop mode opened (ADR 0070). It lasts until it is left, a game starts, or the stream ends or starts again:
    /// each stream begins in the normal mode.</summary>
    public static LiveSession DesktopOpened(LiveSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session.Stream is null ? session : session with { Desktop = true };
    }

    public static LiveSession DesktopClosed(LiveSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session with { Desktop = false };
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

    /// <summary>The name of the game that is leaving; null when nobody knows it.</summary>
    public static LiveSession GameNamed(LiveSession session, string? name)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session with { Game = session.Game with { Name = name } };
    }

    /// <summary>The game is in front, and from now on its window is watched. A request to close from before did not take it away
    /// and counts no more.</summary>
    public static LiveSession GameOnScreen(LiveSession session, ProcessIdentity process, nint window)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session with { Game = session.Game with { Window = new LiveGameWindow(process, window), CloseRequest = null } };
    }

    /// <summary>Nobody watches the window any more: one that was there is unknown now, and one that went stays gone.</summary>
    public static LiveSession GameUnwatched(LiveSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session.Game.Window is { GoneAt: null } ? session with { Game = session.Game with { Window = null } } : session;
    }

    /// <summary>The window that was watched went. The program is kept: a game that restarts comes back with the same
    /// one (D-CORTINA-JOGO-REINICIA).</summary>
    public static LiveSession GameWindowGone(LiveSession session, DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session.Game.Window is { GoneAt: null } window
            ? session with { Game = session.Game with { Window = window with { GoneAt = at } } }
            : session;
    }

    /// <summary>Somebody is about to ask the game to close, and says its name; null when nobody knows it. Its window is not
    /// watched any more, and one that went is not expected back.</summary>
    public static LiveSession GameClosing(LiveSession session, string? name)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session with { Game = session.Game with { Name = name, Window = null } };
    }

    /// <summary>The request to close reached the game. It outlives the stream, which can end before the game
    /// answers.</summary>
    public static LiveSession CloseRequested(LiveSession session, ProcessIdentity process, DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session with { Game = session.Game with { CloseRequest = new LiveCloseRequest(process, at) } };
    }

    /// <summary>The game that was asked to close was looked at (CE1). Only the request it got learns it: another game may have
    /// started meanwhile.</summary>
    /// <param name="session">What is known.</param>
    /// <param name="process">The game.</param>
    /// <param name="goneAt">Since when it has no window; null while it has one, or when nobody counts any more.</param>
    public static LiveSession GameLeaving(LiveSession session, ProcessIdentity process, DateTimeOffset? goneAt)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session.Game.CloseRequest is { } request && request.Process == process
            ? session with { Game = session.Game with { CloseRequest = request with { GoneAt = goneAt } } }
            : session;
    }

    /// <summary>The game does not leave, and the person is asked what to do (CE1); null when there is nothing to ask any more.
    /// Like <see cref="GameLeaving"/>, only the request it got learns it.</summary>
    public static LiveSession GameAskedAbout(LiveSession session, ProcessIdentity process, LiveGameQuestion? question)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session.Game.CloseRequest is { } request && request.Process == process
            ? session with { Game = session.Game with { CloseRequest = request with { Question = question } } }
            : session;
    }

    /// <summary>Playnite's own window went with no game open: the person is leaving, and no game is expected back.</summary>
    public static LiveSession PlayniteLeft(LiveSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session with { Game = session.Game with { Window = null } };
    }

    /// <summary>"End session" reached <paramref name="stage"/>. The first one says whether there was a game to close, and then
    /// nobody waits for a window of it. The end of the stream is part of it. The stages only go forward: an earlier one belongs to
    /// another ending.</summary>
    public static LiveSession EndingReached(LiveSession session, EndSessionStage stage)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session.Ending is { } ending && stage >= ending.Stage
            ? session with { Ending = ending with { Stage = stage, WithLeftovers = ending.WithLeftovers || stage == EndSessionStage.ClosingLeftovers } }
            : session with
            {
                Ending = new LiveEnding(stage, WithGame: stage == EndSessionStage.ClosingGame),
                Game = session.Game with { Window = null },
            };
    }

    /// <summary>What keeps the stream open after Playnite closed (CE3); null when nothing does any more.</summary>
    public static LiveSession EndingHeldBy(LiveSession session, LiveHolder? holder)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session.Ending is { } ending ? session with { Ending = ending with { HeldBy = holder } } : session;
    }

    /// <summary>The question goes on about fewer programs, with the time it had. One answered meanwhile does not come back.</summary>
    /// <param name="session">What is known.</param>
    /// <param name="holder">Who is left; its question is not read.</param>
    public static LiveSession EndingAsksAbout(LiveSession session, LiveHolder holder)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(holder);

        return session.Ending?.HeldBy is { } before ? EndingHeldBy(session, holder with { Question = before.Question }) : session;
    }

    /// <summary>The person answered about what keeps the stream open, or nobody waits for the answer any more.</summary>
    public static LiveSession EndingAnswered(LiveSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session.Ending?.HeldBy is { Question: not null } holder ? EndingHeldBy(session, holder with { Question = null }) : session;
    }

    /// <summary>"End session" has nothing more to do.</summary>
    /// <param name="session">What is known.</param>
    /// <param name="ended">Everything was closed: with the stream still on, its end is the part that is missing. False: it
    /// stopped halfway.</param>
    public static LiveSession EndingFinished(LiveSession session, bool ended)
    {
        ArgumentNullException.ThrowIfNull(session);

        return ended && session.Stream is not null ? session : session with { Ending = null };
    }

    /// <summary>A store is in front, and the curtain leaves it there: the person has something to do in it.</summary>
    public static LiveSession StoreInFront(LiveSession session, CurtainLauncher launcher, nint window)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session with { Store = new LiveStoreFacts(launcher, window, LiveStorePlace.InFront) };
    }

    /// <summary>A store is in front, and the curtain asks it out of sight.</summary>
    public static LiveSession StoreHidden(LiveSession session, CurtainLauncher launcher, nint window)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session with { Store = new LiveStoreFacts(launcher, window, LiveStorePlace.Hidden) };
    }

    /// <summary>No store is in front. One that was can have been closed, minimized or covered: nobody knows. A hidden one stays
    /// hidden.</summary>
    public static LiveSession StoreLeftFront(LiveSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session.Store is { Place: LiveStorePlace.InFront } store ? session with { Store = store with { Place = null } } : session;
    }

    /// <summary>The app shows or takes away something of its own. Only the curtain looks at the stores: when it goes, nobody
    /// knows whether one is still in front.</summary>
    public static LiveSession ScreenChanged(LiveSession session, LiveScreens screen, bool shown)
    {
        ArgumentNullException.ThrowIfNull(session);

        LiveSession next = session with { Screens = shown ? session.Screens | screen : session.Screens & ~screen };
        return !shown && screen.HasFlag(LiveScreens.Curtain) ? StoreLeftFront(next) : next;
    }

    private static LiveGameFacts Told(LiveGameFacts game, string name, string source, string folder, string coverPath) => game with
    {
        Name = name,
        Source = Known(source),
        Folder = Known(folder),
        Cover = coverPath.Length == 0 ? null : new LiveGameCover(name, coverPath),
        FollowedByPlaynite = true,
    };

    private static string? Known(string text) => string.IsNullOrEmpty(text) ? null : text;
}

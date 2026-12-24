namespace SunshineHelper.Domain.Session;

/// <summary>A game that was asked to close and still runs.</summary>
/// <param name="AskedAt">When it was asked, later by the time that did not count.</param>
/// <param name="GoneAt">Since when it has no window a person can see, moved the same way; null while it has one.</param>
/// <param name="ReadAt">The last time it was looked at.</param>
public sealed record LeavingGame(DateTimeOffset AskedAt, DateTimeOffset? GoneAt, DateTimeOffset ReadAt);

public enum LeavingGameStep
{
    Wait,

    /// <summary>It has had no window for <see cref="LeavingGameRule.WithoutWindow"/>: nothing is left to ask, and it is
    /// stuck.</summary>
    End,

    /// <summary>It still has a window, so it may be asking something; or it is stuck without one and nobody asked it to close. The
    /// person says whether to end it. Goes on until they answer, the window goes or comes back, or the time to answer runs
    /// out.</summary>
    Ask,

    /// <summary>It still has a window and the request ran out, or nobody answered: the app leaves it alone.</summary>
    StillOpen,
}

/// <summary>
/// When the app ends, on its own, a game the person asked to close (CE1, addendum 14 of
/// docs/adr/0016-fechar-jogo-pelo-controle.md): only one that has had no window for 45 s. Pure: what is seen and the instant
/// come as parameters.
/// </summary>
public static class LeavingGameRule
{
    /// <summary>How long a game may go on without a window. The slowest normal exit measured took 35.3 s.</summary>
    public static readonly TimeSpan WithoutWindow = TimeSpan.FromSeconds(45);

    /// <summary>How long a request counts while the game keeps its window: later the person may be playing again.</summary>
    public static readonly TimeSpan RequestHolds = TimeSpan.FromSeconds(45);

    /// <summary>How long after the request a game that keeps its window is asked about.</summary>
    public static readonly TimeSpan AskAfter = TimeSpan.FromSeconds(15);

    /// <summary>How long the person has to answer about a game that is stuck: the same 30 s as for one with a window.</summary>
    public static readonly TimeSpan AnswerWithin = RequestHolds - AskAfter;

    /// <summary>Longer than this between two readings and the PC slept, or was too busy for the game to leave either.</summary>
    public static readonly TimeSpan LongestGap = TimeSpan.FromSeconds(10);

    /// <param name="askedAt">When the game was asked to close.</param>
    /// <param name="before">What the last reading of the same game left, when it had been asked before: the time without a window
    /// goes on. One from long ago counts for nothing, because the window may have come back unseen.</param>
    public static LeavingGame Start(DateTimeOffset askedAt, LeavingGame? before = null) =>
        before is not null && askedAt - before.ReadAt <= LongestGap ? before with { AskedAt = askedAt } : new LeavingGame(askedAt, null, askedAt);

    /// <param name="game">What the last reading left.</param>
    /// <param name="now">The instant of this one.</param>
    /// <param name="hasWindow">The game has a window the person can see, minimized or not.</param>
    /// <param name="frozen">The overlay froze it: it cannot leave, so its time does not count.</param>
    /// <param name="shownLimit">How long after the request a game with a window is given up on.</param>
    /// <param name="askAfter">How long after the request the person is asked about it; null when nobody can answer.</param>
    /// <param name="requested">The app was told to close it. False: the person left by its own menu, and without an answer it is
    /// never ended.</param>
    public static (LeavingGame Next, LeavingGameStep Step) Read(
        LeavingGame game, DateTimeOffset now, bool hasWindow, bool frozen, TimeSpan shownLimit, TimeSpan? askAfter = null, bool requested = true)
    {
        ArgumentNullException.ThrowIfNull(game);

        TimeSpan since = now - game.ReadAt;
        TimeSpan lost = frozen || since > LongestGap ? since : TimeSpan.Zero;
        DateTimeOffset asked = game.AskedAt + lost;
        DateTimeOffset? gone = hasWindow ? null : game.GoneAt + lost ?? now;
        LeavingGameStep step = frozen ? LeavingGameStep.Wait
            : now - gone >= WithoutWindow && requested ? LeavingGameStep.End
            : now - gone >= WithoutWindow + AnswerWithin ? LeavingGameStep.StillOpen
            : now - gone >= WithoutWindow ? LeavingGameStep.Ask
            : hasWindow && now - asked >= shownLimit ? LeavingGameStep.StillOpen
            : hasWindow && now - asked >= askAfter ? LeavingGameStep.Ask
            : LeavingGameStep.Wait;
        return (new LeavingGame(asked, gone, now), step);
    }
}

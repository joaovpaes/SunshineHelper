namespace SunshineHelper.Domain.Session;

/// <summary>What a program that was opened in the stream is to the app.</summary>
public enum LeftoverKind
{
    /// <summary>A store the app knows: it holds nothing the person could lose.</summary>
    Store,

    /// <summary>Any other program.</summary>
    Other,

    /// <summary>On a list of the person's: never ended without asking.</summary>
    Protected,

    /// <summary>It runs as administrator or belongs to Windows: the app cannot, or must not, close it.</summary>
    OutOfReach,
}

/// <summary>One program that keeps the stream open.</summary>
/// <param name="Kind">What it is to the app.</param>
/// <param name="HasWindow">Whether the person can see a window of it, minimized or not.</param>
/// <param name="Chosen">The person was asked about it and chose to end it.</param>
public sealed record StreamLeftover(LeftoverKind Kind, bool HasWindow, bool Chosen = false);

public enum LeftoverAction
{
    /// <summary>Ask it to close, like clicking its X.</summary>
    Ask,

    Wait,

    /// <summary>End it.</summary>
    End,

    /// <summary>Only the person can say.</summary>
    AskPerson,

    LeaveAlone,
}

/// <summary>
/// What to do with the programs that keep the stream open after Playnite closed (CE3, addendum CE3 of
/// docs/adr/0068-encerrar-sessao-pelo-overlay.md). Sunshine only ends the stream when nothing it opened is left. A store goes by
/// itself after <see cref="ClosesWithin"/>, and so does what shows no window; the rest is up to the person.
/// </summary>
public static class StreamLeftoverRule
{
    /// <summary>How long a program has to close on its own.</summary>
    public static TimeSpan ClosesWithin { get; } = TimeSpan.FromSeconds(15);

    /// <summary>How long the person has to answer: the same as for a game that does not close (CE1). Without an answer nobody is
    /// ended.</summary>
    public static TimeSpan AnswerWithin { get; } = TimeSpan.FromSeconds(30);

    /// <summary>One action for each program, in the same order.</summary>
    public static IReadOnlyList<LeftoverAction> Decide(IReadOnlyList<StreamLeftover> left, TimeSpan sinceAsked)
    {
        ArgumentNullException.ThrowIfNull(left);

        if (sinceAsked < ClosesWithin)
        {
            return [.. left.Select(Early)];
        }

        LeftoverAction[] actions = [.. left.Select(Late)];

        // What the person may choose to keep can depend on the others (a game on its store).
        return actions.Contains(LeftoverAction.AskPerson)
            ? [.. actions.Zip(left, (action, program) => action == LeftoverAction.End && !program.Chosen ? LeftoverAction.Wait : action)]
            : actions;
    }

    /// <summary>Which one the person reads the name of: the one only they can decide about, then a store, then one with a
    /// window.</summary>
    /// <param name="left">The programs; at least one.</param>
    /// <param name="actions">What <see cref="Decide"/> said about them.</param>
    public static int Named(IReadOnlyList<StreamLeftover> left, IReadOnlyList<LeftoverAction> actions)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(actions);

        return Enumerable.Range(0, left.Count).MinBy(i =>
            actions[i] == LeftoverAction.AskPerson ? 0
            : left[i].Kind == LeftoverKind.Store ? 1
            : left[i].HasWindow ? 2
            : 3);
    }

    private static LeftoverAction Early(StreamLeftover program) => program.Kind switch
    {
        LeftoverKind.OutOfReach => LeftoverAction.LeaveAlone,
        LeftoverKind.Protected => LeftoverAction.Wait,
        _ => program.HasWindow ? LeftoverAction.Ask : LeftoverAction.Wait,
    };

    private static LeftoverAction Late(StreamLeftover program) => program.Kind switch
    {
        LeftoverKind.OutOfReach => LeftoverAction.LeaveAlone,
        _ when program.Chosen => LeftoverAction.End,
        LeftoverKind.Protected => LeftoverAction.AskPerson,
        LeftoverKind.Store => LeftoverAction.End,
        _ => program.HasWindow ? LeftoverAction.AskPerson : LeftoverAction.End,
    };
}

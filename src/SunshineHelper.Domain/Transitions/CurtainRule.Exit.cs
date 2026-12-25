using SunshineHelper.Domain.Session;

namespace SunshineHelper.Domain.Transitions;

/// <summary>Where the way out of the curtain leads (CE2).</summary>
public enum CurtainExit
{
    /// <summary>To Playnite: a start counts as cancelled, and a game that is closing goes on closing behind it. Nothing is
    /// closed.</summary>
    BackToPlaynite,

    /// <summary>To whatever is on the screen: there may be no Playnite yet while connecting, or not any more when the session
    /// ends.</summary>
    SeeScreen,
}

/// <summary>The way out written on a curtain that takes long, on B (CE2, addendum of docs/adr/0034-transicoes-sem-windows.md). To go
/// on waiting, the person presses nothing.</summary>
public static partial class CurtainRule
{
    /// <summary>The question about a game that does not close comes up to 2 s after its own time (CE1): the way out of that
    /// curtain waits for it, so one bar does not flash before the other.</summary>
    private static readonly TimeSpan _afterTheGameQuestion = TimeSpan.FromSeconds(3);

    /// <summary>Null for the curtain of a person who left Playnite: its end is the end of the stream.</summary>
    public static CurtainExit? ExitOf(CurtainKind kind) => kind switch
    {
        CurtainKind.PlayniteLeft => null,
        CurtainKind.Connect or CurtainKind.EndSession => CurtainExit.SeeScreen,
        _ => CurtainExit.BackToPlaynite,
    };

    /// <summary>"End session" reached <paramref name="stage"/> (CE3): each one has the whole limit of the curtain, and in the last one the
    /// way out says that the stream did not end. A question on screen keeps the time to answer. Only with its switch on, whatever the one
    /// of the other curtains says.</summary>
    public static CurtainState EndingReached(CurtainState state, EndSessionStage stage, DateTimeOffset now, CurtainTimings timings) =>
        timings.StreamStays is { } stays && state.Phase != CurtainPhase.Hidden && state is { Kind: CurtainKind.EndSession, StreamOver: false }
            ? state with { Deadline = state.AboutGame is null ? now + timings.EndSession : state.Deadline, ExitAt = stage == EndSessionStage.EndingStream ? now + stays : null }
            : state;

    /// <summary>The person took the way out. The curtain only leaves with Playnite in front, like at the end of any game.</summary>
    public static CurtainStep TakeExit(CurtainState state, DateTimeOffset now, CurtainTimings timings)
    {
        if (!state.Exit)
        {
            return new(state, CurtainActions.None);
        }

        if (ExitOf(state.Kind) == CurtainExit.SeeScreen)
        {
            return End(state);
        }

        CurtainActions question = state.Phase == CurtainPhase.Attention ? CurtainActions.HideAttention : CurtainActions.None;
        return new(
            Covering(CurtainKind.BackToPlaynite, now, timings) with { PlayniteAskedAt = now },
            question | CurtainActions.FocusPlaynite | CurtainActions.UpdateContent);
    }

    /// <summary>Going back to Playnite is already the way out, and its limit is as short as this wait.</summary>
    private static DateTimeOffset? ExitTime(CurtainKind kind, DateTimeOffset now, CurtainTimings timings) => kind switch
    {
        CurtainKind.Connect or CurtainKind.Launch or CurtainKind.GameEnded => now + timings.Exit,
        CurtainKind.Close => now + timings.Exit + _afterTheGameQuestion,
        _ => null,
    };

    /// <summary>The curtain again, after the store the person went to see. The way out is there from the start: they may have closed it
    /// (D-LOJA-FECHADA-CORTINA). It does not go back to Playnite at once because a store also hides when the game is about to open, and
    /// from outside both look the same.</summary>
    private static CurtainState BackFromStore(CurtainKind kind, DateTimeOffset now, CurtainTimings timings)
    {
        CurtainState back = Covering(kind, now, timings) with { AttentionAsked = true };
        return back with
        {
            ExitAt = back.ExitAt is null ? null : now,
            Deadline = kind == CurtainKind.Launch && timings.AfterStore is { } wait ? now + wait : back.Deadline,
        };
    }

    /// <summary>The way out shows up on a curtain that asks nothing. It takes the place of a question that just left.</summary>
    private static CurtainStep OfferExit(CurtainStep step, DateTimeOffset now, CurtainTimings timings) =>
        (step.State.Kind == CurtainKind.EndSession ? timings.StreamStays : timings.Exit) is not null && step.State is { Phase: CurtainPhase.Covering, Exit: false, ExitAt: { } at } && now >= at
            ? new(step.State with { Exit = true }, (step.Actions & ~CurtainActions.HideAttention) | CurtainActions.ShowAttention)
            : step;
}

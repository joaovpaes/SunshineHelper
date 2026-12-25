using SunshineHelper.Domain.Session;

namespace SunshineHelper.Domain.Transitions;

/// <summary>The question about a game that does not leave (CE1, addendum 14 of docs/adr/0016-fechar-jogo-pelo-controle.md), or about
/// what keeps the stream open (CE3). It takes the place of the one about a store, and while it is up the limit of the curtain is the
/// one of the answer.</summary>
public static partial class CurtainRule
{
    /// <summary>Shows the question while there is something to ask, and takes it away when there is not any more.</summary>
    /// <param name="state">The curtain.</param>
    /// <param name="question">What whoever follows the game waits for; null when it is nothing.</param>
    /// <param name="now">The instant.</param>
    /// <param name="timings">The limits of the curtain.</param>
    public static CurtainStep AskAboutGame(CurtainState state, LiveGameQuestion? question, DateTimeOffset now, CurtainTimings timings)
    {
        if (question is not null && now < question.Until && Asks(state.Kind, question.About)
            && state is { Phase: CurtainPhase.Covering or CurtainPhase.Attention, AboutGame: null, GameLeftAt: null, StreamOver: false })
        {
            return new(state with { Phase = CurtainPhase.Attention, AboutGame = question.About, Deadline = question.Until, Exit = false }, CurtainActions.ShowAttention);
        }

        // At the limit whoever follows the game stops asking too: the way out is still the one of a question nobody answered.
        return question is null && state.AboutGame is not null && now < state.Deadline
            ? GoOn(state, now, timings)
            : new(state, CurtainActions.None);
    }

    /// <param name="state">The curtain with the question.</param>
    /// <param name="end">End the game: the curtain stays for what comes next. Otherwise the game is left as it is.</param>
    /// <param name="now">The instant.</param>
    /// <param name="timings">The limits of the curtain.</param>
    public static CurtainStep AnswerAboutGame(CurtainState state, bool end, DateTimeOffset now, CurtainTimings timings) =>
        state.AboutGame is null ? new(state, CurtainActions.None)
            : !end ? LeaveGame(state)
            : GoOn(
                state with { ExitAt = ExitTime(state.Kind, now, timings), PlayniteAskedAt = state.Kind == CurtainKind.GameEnded ? now : state.PlayniteAskedAt },
                now,
                timings);

    /// <summary>A game that was asked to close, by itself or with the session; one the person left by its own menu; or what is left
    /// when the session ends.</summary>
    private static bool Asks(CurtainKind kind, GameQuestion about) => about switch
    {
        GameQuestion.Stuck => kind == CurtainKind.GameEnded,
        GameQuestion.HoldsStream => kind == CurtainKind.EndSession,
        _ => kind is CurtainKind.Close or CurtainKind.EndSession,
    };

    /// <summary>The curtain without the question. The time to answer took the place of its limit: the end of the session has a
    /// whole one again, unless the stream already ended, and a game that is gone has the one of going back to Playnite.</summary>
    private static CurtainStep GoOn(CurtainState state, DateTimeOffset now, CurtainTimings timings) => new(
        state with
        {
            Phase = CurtainPhase.Covering,
            AboutGame = null,
            Deadline = state.Kind switch
            {
                CurtainKind.EndSession when !state.StreamOver => now + timings.EndSession,
                CurtainKind.GameEnded => now + timings.BackToPlaynite,
                _ => state.Deadline,
            },
        },
        CurtainActions.HideAttention);

    /// <summary>The game, or the program, stays as it is: the person chose it, or did not answer in time. They see it or, for a game
    /// that has no window, Playnite.</summary>
    private static CurtainStep LeaveGame(CurtainState state) => new(
        CurtainState.Hidden,
        CurtainActions.HideAttention | CurtainActions.Hide | (state.AboutGame == GameQuestion.Stuck ? CurtainActions.FocusPlaynite : CurtainActions.ShowGame));
}

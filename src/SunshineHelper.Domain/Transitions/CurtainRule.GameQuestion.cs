namespace SunshineHelper.Domain.Transitions;

/// <summary>The question about the game that was asked to close and still has its window (CE1, addendum 14 of
/// docs/adr/0016-fechar-jogo-pelo-controle.md). It takes the place of the one about a store, and its limit is the one of the
/// curtain: 45 s after the request.</summary>
public static partial class CurtainRule
{
    /// <summary>The person sees the game: they chose it, or did not answer in time.</summary>
    private static CurtainStep SeeGame => new(CurtainState.Hidden, CurtainActions.HideAttention | CurtainActions.Hide | CurtainActions.ShowGame);

    /// <summary>Shows the question while there is something to ask, and takes it away when the game lost its window or left.</summary>
    /// <param name="state">The curtain.</param>
    /// <param name="asking">Whoever closes the game waits for an answer.</param>
    /// <param name="now">The instant.</param>
    public static CurtainStep AskAboutGame(CurtainState state, bool asking, DateTimeOffset now)
    {
        if (asking && state is { Kind: CurtainKind.Close, Phase: CurtainPhase.Covering or CurtainPhase.Attention, AboutGame: false, GameLeftAt: null })
        {
            return new(state with { Phase = CurtainPhase.Attention, AboutGame = true }, CurtainActions.ShowAttention);
        }

        // At the limit whoever closes the game stops asking too: the way out is still the one of a question nobody answered.
        return !asking && state.AboutGame && now < state.Deadline
            ? new(state with { Phase = CurtainPhase.Covering, AboutGame = false }, CurtainActions.HideAttention)
            : new(state, CurtainActions.None);
    }

    /// <param name="state">The curtain with the question.</param>
    /// <param name="end">End the game: the curtain stays until Playnite is back. Otherwise the person sees the game.</param>
    public static CurtainStep AnswerAboutGame(CurtainState state, bool end) =>
        !state.AboutGame ? new(state, CurtainActions.None)
            : end ? new(state with { Phase = CurtainPhase.Covering, AboutGame = false }, CurtainActions.HideAttention)
            : SeeGame;
}

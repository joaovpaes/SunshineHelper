using SunshineHelper.Application.Pause;

namespace SunshineHelper.Application.CloseGame;

/// <summary>
/// One round of the close-game combo (docs/adr/0016-fechar-jogo-pelo-controle.md). A game frozen by
/// the overlay cannot answer "close your window" (docs/adr/0019-pausar-o-jogo-e-combos-menos-intrusivos.md), so it
/// runs again first; with no frozen game the resume does nothing.
/// </summary>
public static class CloseGameRound
{
    /// <summary>Lets a frozen game run again, then closes the game in front.</summary>
    public static async Task<CloseGameOutcome> RunAsync(GamePauseService pause, CloseGameService closeGame, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pause);
        ArgumentNullException.ThrowIfNull(closeGame);

        await pause.ResumeAsync("the close-game combo", cancellationToken).ConfigureAwait(false);
        return await closeGame.HandleComboAsync(cancellationToken).ConfigureAwait(false);
    }
}

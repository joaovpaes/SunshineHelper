namespace SunshineHelper.Domain.Launcher;

public enum PlayniteRestartDecision
{
    /// <summary>Ask Playnite to quit and open it again as a child of the gate.</summary>
    Restart,

    NotOpen,
    GameRunning,
}

/// <summary>
/// Whether the launch-wait gate reopens a Playnite that was already open
/// (docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md). Addendum 8: fullscreen Playnite open.
/// Addendum 10: desktop Playnite open, since it would open the fullscreen one outside the gate's lineage.
/// Never while a game runs. Always on since PV13d (the switches of addenda 8 and 10 were removed).
/// </summary>
public static class PlayniteRestartRule
{
    public static PlayniteRestartDecision Decide(bool fullscreenOpen, bool desktopOpen, bool gameRunning)
    {
        if (!fullscreenOpen && !desktopOpen)
        {
            return PlayniteRestartDecision.NotOpen;
        }

        return gameRunning ? PlayniteRestartDecision.GameRunning : PlayniteRestartDecision.Restart;
    }
}

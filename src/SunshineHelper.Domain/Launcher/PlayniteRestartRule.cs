namespace SunshineHelper.Domain.Launcher;

public enum PlayniteRestartDecision
{
    /// <summary>Ask Playnite to quit and open it again as a child of the gate.</summary>
    Restart,

    SwitchOff,
    NotOpen,
    DesktopOpen,
    GameRunning,
}

/// <summary>
/// Whether the launch-wait gate reopens a Playnite that was already open
/// (docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md). Addendum 8: fullscreen Playnite open,
/// desktop Playnite not, with <c>switchOn</c>. Addendum 10: desktop Playnite open, with
/// <c>desktopSwitchOn</c>, since it would open the fullscreen one outside the gate's lineage.
/// Never while a game runs.
/// </summary>
public static class PlayniteRestartRule
{
    public static PlayniteRestartDecision Decide(bool switchOn, bool desktopSwitchOn, bool fullscreenOpen, bool desktopOpen, bool gameRunning)
    {
        if (desktopOpen && desktopSwitchOn)
        {
            return gameRunning ? PlayniteRestartDecision.GameRunning : PlayniteRestartDecision.Restart;
        }

        if (!switchOn)
        {
            return PlayniteRestartDecision.SwitchOff;
        }

        if (desktopOpen)
        {
            return PlayniteRestartDecision.DesktopOpen;
        }

        if (!fullscreenOpen)
        {
            return PlayniteRestartDecision.NotOpen;
        }

        return gameRunning ? PlayniteRestartDecision.GameRunning : PlayniteRestartDecision.Restart;
    }
}

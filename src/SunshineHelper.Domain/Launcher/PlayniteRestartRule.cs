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
/// (docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md, addendum 8). Only when the
/// switch is on, fullscreen Playnite is open, desktop Playnite is not and no game runs.
/// </summary>
public static class PlayniteRestartRule
{
    public static PlayniteRestartDecision Decide(bool switchOn, bool fullscreenOpen, bool desktopOpen, bool gameRunning)
    {
        if (!switchOn)
        {
            return PlayniteRestartDecision.SwitchOff;
        }

        if (!fullscreenOpen)
        {
            return PlayniteRestartDecision.NotOpen;
        }

        if (desktopOpen)
        {
            return PlayniteRestartDecision.DesktopOpen;
        }

        return gameRunning ? PlayniteRestartDecision.GameRunning : PlayniteRestartDecision.Restart;
    }
}

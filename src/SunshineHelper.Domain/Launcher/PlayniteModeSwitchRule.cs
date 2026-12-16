namespace SunshineHelper.Domain.Launcher;

public enum PlayniteModeSwitchDecision
{
    /// <summary>Ask desktop Playnite to quit, so the stream can end.</summary>
    ShutDownDesktop,

    NoDesktop,
    SwitchOff,

    /// <summary>Desktop Playnite was already open when the gate started the fullscreen one: it did not come from a
    /// switch of mode, so it is left alone.</summary>
    OpenBefore,

    GameRunning,
}

/// <summary>
/// What the launch-wait gate does when fullscreen Playnite closed and desktop Playnite runs: the person switched to
/// window mode, which Playnite opens as a child of the fullscreen one, so Sunshine would keep the stream going
/// (addendum 11 of docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md). Never while a game runs.
/// </summary>
public static class PlayniteModeSwitchRule
{
    public static PlayniteModeSwitchDecision Decide(bool switchOn, bool desktopOpenAtStart, bool desktopOpen, bool gameRunning)
    {
        if (!desktopOpen)
        {
            return PlayniteModeSwitchDecision.NoDesktop;
        }

        if (!switchOn)
        {
            return PlayniteModeSwitchDecision.SwitchOff;
        }

        if (desktopOpenAtStart)
        {
            return PlayniteModeSwitchDecision.OpenBefore;
        }

        return gameRunning ? PlayniteModeSwitchDecision.GameRunning : PlayniteModeSwitchDecision.ShutDownDesktop;
    }
}

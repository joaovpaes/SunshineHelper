namespace SunshineHelper.Domain.Launcher;

public enum PlayniteReopenDecision
{
    /// <summary>Open desktop Playnite again and forget the mark.</summary>
    Reopen,

    NoMark,

    /// <summary>The mark is from before the PC was turned on: forget it.</summary>
    Stale,

    /// <summary>Desktop Playnite runs already: forget the mark.</summary>
    AlreadyOpen,

    /// <summary>Fullscreen Playnite still runs: keep the mark for a later end of session.</summary>
    KeepForLater,
}

/// <summary>
/// Whether the app opens desktop Playnite again after the launch-wait gate closed it
/// (addendum 10 of docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md). Never while fullscreen
/// Playnite runs: opening the desktop one switches Playnite's mode, which would end the stream.
/// </summary>
public static class PlayniteReopenRule
{
    public static PlayniteReopenDecision Decide(bool marked, bool fromThisBoot, bool desktopOpen, bool fullscreenOpen)
    {
        if (!marked)
        {
            return PlayniteReopenDecision.NoMark;
        }

        if (!fromThisBoot)
        {
            return PlayniteReopenDecision.Stale;
        }

        if (desktopOpen)
        {
            return PlayniteReopenDecision.AlreadyOpen;
        }

        return fullscreenOpen ? PlayniteReopenDecision.KeepForLater : PlayniteReopenDecision.Reopen;
    }
}

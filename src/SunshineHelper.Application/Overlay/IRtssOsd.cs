namespace SunshineHelper.Application.Overlay;

/// <summary>
/// RTSS's on-screen statistics (the OSD): whether RTSS draws them over the game, read and changed through RTSS's own
/// hooks library (I32, addendum I32 of docs/adr/0015-overlay-pelo-controle.md). Never starts RTSS and never touches its
/// profiles.
/// </summary>
public interface IRtssOsd
{
    /// <summary>True when RTSS shows the statistics, false when it hides them; null while RTSS is closed or cannot be
    /// asked.</summary>
    bool? Read();

    /// <summary>Asks RTSS to show or hide the statistics and returns what it reads afterwards (null while RTSS is
    /// closed or cannot be asked).</summary>
    bool? Change(bool visible);
}

namespace SunshineHelper.Application.Audio;

/// <summary>What the Windows mixer says about the Playnite audio sessions.</summary>
public enum PlayniteMixerState
{
    /// <summary>Playnite has no audio session right now (closed, or silent since it opened).</summary>
    NoSession,

    NotMuted,

    Muted,
}

/// <summary>
/// The Windows mixer, seen only through Playnite's own sessions (docs/adr/0063). It never touches
/// volume, the system audio or any other program. The real adapter (Core Audio) is the Q4b slice.
/// </summary>
public interface IPlayniteMixer
{
    /// <summary>Read-only. Muted when every Playnite session is muted.</summary>
    PlayniteMixerState Read();

    /// <summary>Sets the mute of the Playnite sessions. Returns how many sessions changed (0: none to change).</summary>
    int SetMuted(bool muted);
}

/// <summary>Whether a game is open through Playnite, from <c>playnite-game.json</c> (ADR 0022).</summary>
public interface IPlayniteGameSignal
{
    bool GameIsOpen();

    /// <summary>Calls <paramref name="changed"/> when the file appears, changes or goes away: by file
    /// system event, never by a polling loop (P13). Dispose to stop.</summary>
    IDisposable Watch(Action changed);
}

/// <summary>The note <c>playnite-audio-muted.json</c>: proof that this app (not the person) muted
/// Playnite. Written before muting, deleted after unmuting.</summary>
public interface IPlayniteMuteNote
{
    bool Exists();

    void Write();

    void Delete();
}

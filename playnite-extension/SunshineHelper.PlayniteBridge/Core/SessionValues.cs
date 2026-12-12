using System;

namespace SunshineHelper.PlayniteBridge;

/// <summary>
/// The three Playnite options the stream session changes and saves (ADR 0034 table; ADR 0035, addendum E12c). The
/// fourth, the background music, lives only in memory in Playnite, so it is muted and unmuted without a backup.
/// </summary>
internal readonly struct SessionValues : IEquatable<SessionValues>
{
    /// <summary>During the session: Playnite stays on screen when the game starts, comes back when it closes and leaves
    /// the launchers open.</summary>
    public static readonly SessionValues ForSession = new(minimizeAfterGameStartup: false, afterGameClose: Restore, shutdownClients: false);

    /// <summary>Playnite's <c>AfterGameCloseOptions</c>: None = 0, Restore = 1, RestoreOnlyFromUI = 2, Exit = 3.</summary>
    public const int Restore = 1;

    public const int LastAfterGameClose = 3;

    public SessionValues(bool minimizeAfterGameStartup, int afterGameClose, bool shutdownClients)
    {
        MinimizeAfterGameStartup = minimizeAfterGameStartup;
        AfterGameClose = afterGameClose;
        ShutdownClients = shutdownClients;
    }

    /// <summary><c>FullscreenSettings.MinimizeAfterGameStartup</c> (fullscreen mode).</summary>
    public bool MinimizeAfterGameStartup { get; }

    /// <summary><c>PlayniteSettings.AfterGameClose</c> (desktop mode; fullscreen always comes back).</summary>
    public int AfterGameClose { get; }

    /// <summary><c>PlayniteSettings.ClientAutoShutdown.ShutdownClients</c>.</summary>
    public bool ShutdownClients { get; }

    public static bool IsValidAfterGameClose(int value) => value >= 0 && value <= LastAfterGameClose;

    /// <summary>The person's values back, except where the person changed an option during the session: a value that no
    /// longer equals the session's is the person's and stays.</summary>
    public SessionValues RestoredFrom(SessionValues backup) => new(
        MinimizeAfterGameStartup == ForSession.MinimizeAfterGameStartup ? backup.MinimizeAfterGameStartup : MinimizeAfterGameStartup,
        AfterGameClose == ForSession.AfterGameClose ? backup.AfterGameClose : AfterGameClose,
        ShutdownClients == ForSession.ShutdownClients ? backup.ShutdownClients : ShutdownClients);

    public bool Equals(SessionValues other) =>
        MinimizeAfterGameStartup == other.MinimizeAfterGameStartup
        && AfterGameClose == other.AfterGameClose
        && ShutdownClients == other.ShutdownClients;

    public override bool Equals(object? obj) => obj is SessionValues other && Equals(other);

    public override int GetHashCode() => (MinimizeAfterGameStartup ? 1 : 0) | (ShutdownClients ? 2 : 0) | (AfterGameClose << 2);

    public override string ToString() =>
        $"minimize={MinimizeAfterGameStartup}, afterGameClose={AfterGameClose}, shutdownClients={ShutdownClients}";
}

/// <summary>Playnite's live options, as the extension reaches them (E12c). Every call reports failure instead of
/// throwing: when Playnite changes its types the extension changes nothing.</summary>
internal interface IPlayniteSessionSettings
{
    /// <summary>Playnite's own "music muted" (in memory only; Playnite mutes it during a game itself).</summary>
    bool MusicMuted { get; set; }

    bool TryRead(out SessionValues values);

    bool TryWrite(SessionValues values);
}

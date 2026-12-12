using System;

namespace SunshineHelper.PlayniteBridge;

/// <summary>What one <see cref="SessionKeeper.Sync"/> did, for Playnite's log (no name, no path).</summary>
internal enum SessionSync
{
    /// <summary>No session and nothing to put back.</summary>
    None,

    /// <summary>The session values are in place (the backup was there or was written first).</summary>
    Applied,

    /// <summary>The person's values are back and the backup is gone.</summary>
    Reverted,

    /// <summary>Playnite's options could not be read or written (its types changed): nothing was changed.</summary>
    Unavailable,

    /// <summary>The backup could not be written: nothing was changed.</summary>
    Failed,
}

/// <summary>
/// Keeps Playnite's options in step with the app's stream session (E12c; ADR 0034 table; ADR 0035, addendum E12c). The
/// app writes <c>playnite-session.json</c> while the session is on (its snapshot module) and deletes it at the end;
/// this class applies the session values while the file is there and puts the person's values back when it is gone.
/// <para>Playnite saves its options on exit <em>before</em> telling the extensions, so the session values can end up
/// in its file: the backup stays on disk until they are back, which happens at the next Sync, at the latest when
/// Playnite opens again (P2). Nothing is changed before the backup is safely written.</para>
/// </summary>
internal sealed class SessionKeeper
{
    private readonly BridgeFiles _files;
    private readonly IPlayniteSessionSettings _settings;
    private readonly object _gate = new();
    private bool _mutedMusic;

    public SessionKeeper(BridgeFiles files, IPlayniteSessionSettings settings)
    {
        _files = files ?? throw new ArgumentNullException(nameof(files));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

    /// <summary>Called when Playnite opens, when a game is starting or stopped, and when the session file changes.
    /// Idempotent.</summary>
    /// <param name="gameRunning">A game is open in Playnite: its music mute is then Playnite's, left to it.</param>
    public SessionSync Sync(bool gameRunning = false)
    {
        lock (_gate)
        {
            SessionValues? backup = SessionBackupJson.TryParse(_files.Read(BridgeFiles.SessionBackupFileName));
            return _files.Exists(BridgeFiles.SessionFileName) ? Apply(backup) : Revert(backup, gameRunning);
        }
    }

    private SessionSync Apply(SessionValues? backup)
    {
        if (!_settings.TryRead(out SessionValues current))
        {
            return SessionSync.Unavailable;
        }

        if (backup is null && !_files.Write(BridgeFiles.SessionBackupFileName, SessionBackupJson.Write(current)))
        {
            return SessionSync.Failed;
        }

        if (!current.Equals(SessionValues.ForSession) && !_settings.TryWrite(SessionValues.ForSession))
        {
            return SessionSync.Unavailable;
        }

        // Playnite unmutes its music when a game stops (before telling the extensions): muted again here.
        if (!_settings.MusicMuted)
        {
            _settings.MusicMuted = true;
            _mutedMusic = true;
        }

        return SessionSync.Applied;
    }

    private SessionSync Revert(SessionValues? backup, bool gameRunning)
    {
        if (backup is null)
        {
            // Nothing to put back; a damaged leftover is dropped, never applied.
            _files.Delete(BridgeFiles.SessionBackupFileName);
            return SessionSync.None;
        }

        if (!_settings.TryRead(out SessionValues current))
        {
            return SessionSync.Unavailable; // The backup stays for the next time.
        }

        SessionValues restored = current.RestoredFrom(backup.Value);
        if (!restored.Equals(current) && !_settings.TryWrite(restored))
        {
            return SessionSync.Unavailable;
        }

        _files.Delete(BridgeFiles.SessionBackupFileName);

        if (_mutedMusic && !gameRunning)
        {
            _settings.MusicMuted = false;
        }

        _mutedMusic = false;
        return SessionSync.Reverted;
    }
}

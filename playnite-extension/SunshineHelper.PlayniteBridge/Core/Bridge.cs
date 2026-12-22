using System;

namespace SunshineHelper.PlayniteBridge;

/// <summary>What happened to a notice for the app.</summary>
internal enum NoticeOutcome
{
    Written,
    NoName,
    NotWritten,
}

/// <summary>
/// What the extension does on each Playnite event, without Playnite's types, so it is tested on its own
/// (docs/adr/0035-extensao-do-playnite-em-csharp.md). It reads nothing else from Playnite, changes no setting, opens no
/// network connection and starts no program. Since 1.6.0 (PV13e) it reads no switch of the app: the notices and the cover
/// are always on.
/// </summary>
internal sealed class Bridge
{
    private readonly BridgeFiles _files;
    private readonly Func<DateTime> _utcNow;

    public Bridge(BridgeFiles files, Func<DateTime> utcNow)
    {
        _files = files ?? throw new ArgumentNullException(nameof(files));
        _utcNow = utcNow ?? throw new ArgumentNullException(nameof(utcNow));
    }

    /// <summary>Play was clicked (E12b): tells the app a game is starting, with the cover, before Playnite leaves the
    /// screen. Nothing without a name.</summary>
    public NoticeOutcome GameStarting(string? name, string? installDirectory, string? source, string? coverPath) =>
        Notice(NoticeJson.Starting, name, installDirectory, source, coverPath);

    /// <summary>The start did not happen (E12b).</summary>
    public void GameStartupCancelled(string? name, string? installDirectory, string? source, string? coverPath) =>
        Notice(NoticeJson.Cancelled, name, installDirectory, source, coverPath);

    /// <summary>"Restore the PC" was picked in Playnite's menu (E12d): drops the request the app answers with its own
    /// "Restore now". Only a time stamp; the app drops a request that is not fresh. False when it could not be written.</summary>
    public bool RescueRequested() =>
        _files.Write(
            BridgeFiles.RescueFileName,
            "{\"schemaVersion\":1,\"at\":\"" + _utcNow().ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", System.Globalization.CultureInfo.InvariantCulture) + "\"}");

    /// <summary>Playnite opened: clears the note an old script version could leave.</summary>
    public void ApplicationStarted() => _files.Delete(BridgeFiles.OldMusicNoteName);

    /// <summary>A game started: writes its record, with the cover's path (schema 2). A game without a name writes
    /// nothing.</summary>
    public void GameStarted(string? name, int processId, string? installDirectory, string? source, string? coverPath = null)
    {
        if (name is null || name.Trim().Length == 0)
        {
            return;
        }

        _files.Write(
            BridgeFiles.GameFileName,
            GameRecordJson.Write(name, processId, installDirectory ?? string.Empty, source ?? string.Empty, _utcNow(), coverPath ?? string.Empty));
    }

    /// <summary>The game stopped: the record goes away and the app is told (E12b).</summary>
    public void GameStopped(string? name = null, string? installDirectory = null, string? source = null)
    {
        _files.Delete(BridgeFiles.GameFileName);
        Notice(NoticeJson.Stopped, name, installDirectory, source, coverPath: null);
    }

    private NoticeOutcome Notice(string kind, string? name, string? installDirectory, string? source, string? coverPath)
    {
        if (name is null || name.Trim().Length == 0)
        {
            return NoticeOutcome.NoName;
        }

        bool written = _files.Write(
            BridgeFiles.NoticeFileName,
            NoticeJson.Write(kind, name, installDirectory ?? string.Empty, source ?? string.Empty, coverPath ?? string.Empty, _utcNow()));
        return written ? NoticeOutcome.Written : NoticeOutcome.NotWritten;
    }
}

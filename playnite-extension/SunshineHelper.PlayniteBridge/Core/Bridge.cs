using System;

namespace SunshineHelper.PlayniteBridge;

/// <summary>
/// What the extension does on each Playnite event, without Playnite's types, so it is tested on its own
/// (docs/adr/0035-extensao-do-playnite-em-csharp.md). It reads nothing else from Playnite, changes no setting, opens no
/// network connection and starts no program.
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

    /// <summary>Playnite opened: clears the note an old script version could leave.</summary>
    public void ApplicationStarted() => _files.Delete(BridgeFiles.OldMusicNoteName);

    /// <summary>A game started: writes its record. A game without a name writes nothing.</summary>
    public void GameStarted(string? name, int processId, string? installDirectory, string? source)
    {
        if (name is null || name.Trim().Length == 0)
        {
            return;
        }

        _files.Write(
            BridgeFiles.GameFileName,
            GameRecordJson.Write(name, processId, installDirectory ?? string.Empty, source ?? string.Empty, _utcNow()));
    }

    /// <summary>The game stopped: the record goes away.</summary>
    public void GameStopped() => _files.Delete(BridgeFiles.GameFileName);
}

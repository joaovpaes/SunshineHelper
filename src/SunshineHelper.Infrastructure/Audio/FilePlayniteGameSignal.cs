using SunshineHelper.Application.Audio;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Infrastructure.Playnite;

namespace SunshineHelper.Infrastructure.Audio;

/// <summary>Whether <c>playnite-game.json</c> exists, watched by a file system event, never by a loop
/// (docs/adr/0063, P13). Read-only: the app never writes the file.</summary>
public sealed class FilePlayniteGameSignal : IPlayniteGameSignal
{
    private readonly string _path;

    public FilePlayniteGameSignal(string? path = null)
    {
        _path = path ?? FilePlayniteGameSource.DefaultPath();
    }

    public bool GameIsOpen() => File.Exists(_path);

    public IDisposable Watch(Action changed)
    {
        ArgumentNullException.ThrowIfNull(changed);
        string folder = Path.GetDirectoryName(_path)!;
        Directory.CreateDirectory(folder);
        var watcher = new FileSystemWatcher(folder, Path.GetFileName(_path))
        {
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime,
        };
        FileSystemEventHandler onChange = (_, _) => changed();
        RenamedEventHandler onRename = (_, _) => changed();
        watcher.Created += onChange;
        watcher.Changed += onChange;
        watcher.Deleted += onChange;
        watcher.Renamed += onRename;
        watcher.EnableRaisingEvents = true;
        return watcher;
    }
}

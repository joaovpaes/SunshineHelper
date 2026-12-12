using SunshineHelper.Application.Playnite;
using SunshineHelper.Infrastructure.Audio;

namespace SunshineHelper.Infrastructure.Playnite;

/// <summary><c>playnite-event.json</c> in the app's data folder (E12b). Read-only: the app never writes or deletes it.</summary>
public sealed class FilePlayniteNoticeSource : IPlayniteNoticeSource
{
    private readonly string _path;

    public FilePlayniteNoticeSource(string? path = null)
    {
        _path = path ?? Path.Combine(FilePlayniteMuteNote.DataFolder(), PlayniteNotice.FileName);
    }

    public string? Read()
    {
        try
        {
            var info = new FileInfo(_path);
            if (!info.Exists || info.Length > PlayniteNotice.MaxBytes)
            {
                return null;
            }

            using var stream = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public IDisposable Watch(Action changed)
    {
        ArgumentNullException.ThrowIfNull(changed);
        string folder = Path.GetDirectoryName(_path)!;
        Directory.CreateDirectory(folder);
        var watcher = new FileSystemWatcher(folder, Path.GetFileName(_path))
        {
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime,
        };
        watcher.Created += (_, _) => changed();
        watcher.Changed += (_, _) => changed();
        watcher.Renamed += (_, _) => changed();
        watcher.EnableRaisingEvents = true;
        return watcher;
    }
}

using System.ComponentModel;
using System.Diagnostics;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Domain.Launcher;

namespace SunshineHelper.Infrastructure.Playnite;

/// <summary><see cref="IPlayniteGameReader"/> over the disk. Read-only: the app never writes or deletes the file. The app makes
/// one and hands it to everyone, so it is safe from any thread. The launch-wait gate is another program and reads the file by
/// itself (<c>WindowsPlayniteRestartProbe</c>).</summary>
public sealed class FilePlayniteGameReader : IPlayniteGameReader
{
    private static readonly string[] _playniteProcesses = ["Playnite.FullscreenApp", "Playnite.DesktopApp"];

    private readonly string _path;
    private readonly Func<IReadOnlyCollection<DateTimeOffset>> _playniteStartedAt;
    private readonly IDiagnosticLog _log;

    /// <summary>The write time, in ticks, of the last file told to be left over.</summary>
    private long _loggedLeftOver;

    public FilePlayniteGameReader(
        IDiagnosticLog log,
        string? path = null,
        Func<IReadOnlyCollection<DateTimeOffset>>? playniteStartedAt = null)
    {
        ArgumentNullException.ThrowIfNull(log);

        _log = log;
        _path = path ?? DefaultPath();
        _playniteStartedAt = playniteStartedAt ?? RunningPlayniteStartTimes;
    }

    public static string DefaultPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SunshineHelper",
        PlayniteGameRecord.FileName);

    /// <remarks>Only the time of the file counts, never its text: one that cannot be understood still means a game is open
    /// (<see cref="PlayniteGameFileRule"/>).</remarks>
    public bool GameIsOpen()
    {
        var file = new FileInfo(_path);
        if (!file.Exists)
        {
            return false;
        }

        DateTime writtenUtc = file.LastWriteTimeUtc;
        PlayniteGameFileState state = PlayniteGameFileRule.Decide(
            fileExists: true,
            new DateTimeOffset(writtenUtc, TimeSpan.Zero),
            _playniteStartedAt());

        // Once per file: everyone asks, and at every event.
        if (state == PlayniteGameFileState.LeftOver && Interlocked.Exchange(ref _loggedLeftOver, writtenUtc.Ticks) != writtenUtc.Ticks)
        {
            _log.Write(DiagnosticLevel.Info, "audio", DiagnosticEvents.AudioStaleGameSignal, "playnite-game.json is left over from a Playnite that is no longer running: no game counted as open");
        }

        return state == PlayniteGameFileState.GameOpen;
    }

    /// <remarks>Whether some Playnite still runs is not looked up: it costs a walk through the process list, and the answer is the
    /// same.</remarks>
    public PlayniteGameRecord? GameThatMayBeOpen()
    {
        try
        {
            var info = new FileInfo(_path);
            if (!info.Exists || info.Length > PlayniteGameRecord.MaxBytes)
            {
                return null;
            }

            using var stream = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            return PlayniteGameRecord.TryParse(reader.ReadToEnd());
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
        FileSystemEventHandler onChange = (_, _) => changed();
        RenamedEventHandler onRename = (_, _) => changed();
        watcher.Created += onChange;
        watcher.Changed += onChange;
        watcher.Deleted += onChange;
        watcher.Renamed += onRename;
        watcher.EnableRaisingEvents = true;
        return watcher;
    }

    /// <summary>When each running Playnite (fullscreen or desktop) started. A process that exits or denies
    /// access meanwhile is skipped.</summary>
    public static IReadOnlyCollection<DateTimeOffset> RunningPlayniteStartTimes()
    {
        var started = new List<DateTimeOffset>();
        foreach (string name in _playniteProcesses)
        {
            foreach (Process process in Process.GetProcessesByName(name))
            {
                using (process)
                {
                    try
                    {
                        started.Add(new DateTimeOffset(process.StartTime));
                    }
                    catch (Win32Exception)
                    {
                    }
                    catch (InvalidOperationException)
                    {
                    }
                }
            }
        }

        return started;
    }
}

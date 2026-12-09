using System.ComponentModel;
using System.Diagnostics;
using SunshineHelper.Application.Audio;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Launcher;
using SunshineHelper.Infrastructure.Playnite;

namespace SunshineHelper.Infrastructure.Audio;

/// <summary>Whether <c>playnite-game.json</c> means a game is open, watched by a file system event, never by a
/// loop (docs/adr/0063, P13). A file left behind by a Playnite that is gone does not count (F-9,
/// <see cref="PlayniteGameFileRule"/>). Read-only: the app never writes or deletes the file.</summary>
public sealed class FilePlayniteGameSignal : IPlayniteGameSignal
{
    private static readonly string[] _playniteProcesses = ["Playnite.FullscreenApp", "Playnite.DesktopApp"];

    private readonly string _path;
    private readonly Func<IReadOnlyCollection<DateTimeOffset>> _playniteStartedAt;
    private readonly IDiagnosticLog _log;
    private DateTime _loggedLeftOver;

    public FilePlayniteGameSignal(
        string? path = null,
        Func<IReadOnlyCollection<DateTimeOffset>>? playniteStartedAt = null,
        IDiagnosticLog? log = null)
    {
        _path = path ?? FilePlayniteGameSource.DefaultPath();
        _playniteStartedAt = playniteStartedAt ?? RunningPlayniteStartTimes;
        _log = log ?? new NullDiagnosticLog();
    }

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
        if (state == PlayniteGameFileState.LeftOver && writtenUtc != _loggedLeftOver)
        {
            _loggedLeftOver = writtenUtc; // Once per file, not at every event.
            _log.Write(DiagnosticLevel.Info, "audio", DiagnosticEvents.AudioStaleGameSignal, "playnite-game.json is left over from a Playnite that is no longer running: no game counted as open");
        }

        return state == PlayniteGameFileState.GameOpen;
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

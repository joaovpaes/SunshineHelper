using System.ComponentModel;
using System.Diagnostics;
using SunshineHelper.Application.Playnite;

namespace SunshineHelper.Infrastructure.Playnite;

/// <summary>Looks at running programs for <see cref="GameNameResolver"/>. A program that runs as
/// administrator can be named but its path cannot be read from here: it then matches by process
/// id only, which is what the Playnite extension reports for a game it started itself.</summary>
public sealed class WindowsGameProcessLookup : IGameProcessLookup
{
    public string? NameOfProcess(int processId, DateTimeOffset startedNoLaterThan)
    {
        try
        {
            using Process process = Process.GetProcessById(processId);
            string name = process.ProcessName;
            try
            {
                return new DateTimeOffset(process.StartTime) <= startedNoLaterThan ? name : null;
            }
            catch (Win32Exception)
            {
                // A program that runs as administrator can be named but its start time cannot be
                // read. The extension deletes its file when the game stops, so a stale record is
                // rare; the name is still compared with the program being asked about.
                return name;
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception or NotSupportedException)
        {
            return null;
        }
    }

    public IReadOnlyList<string> ExecutablePathsOf(string processName)
    {
        var paths = new List<string>();
        Process[] found;
        try
        {
            found = Process.GetProcessesByName(processName);
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or PlatformNotSupportedException)
        {
            return paths;
        }

        foreach (Process process in found)
        {
            try
            {
                if (process.MainModule?.FileName is { Length: > 0 } path)
                {
                    paths.Add(path);
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or NotSupportedException)
            {
                // Runs as administrator or is gone: no path.
            }
            finally
            {
                process.Dispose();
            }
        }

        return paths;
    }
}

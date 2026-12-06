using System.ComponentModel;
using System.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using SunshineHelper.Infrastructure.CloseGame;
using SunshineHelper.Infrastructure.Launcher;

namespace SunshineHelper.Infrastructure.Pause;

/// <summary>
/// Finds the game Playnite points at (ROADMAP Q2a): by process id, by install folder or by who
/// started whom. Only reads. A program that runs as administrator is found by id and by tree (the
/// system's process list names it), but its folder cannot be read from here, so the folder search
/// leaves it out.
/// </summary>
public sealed class WindowsGameProcessSearch : IGameProcessSearch
{
    public FoundProcess? Find(int processId)
    {
        if (processId <= 0)
        {
            return null;
        }

        try
        {
            using Process process = Process.GetProcessById(processId);
            return Describe(process, system: null);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return null;
        }
    }

    public IReadOnlyList<FoundProcess> WindowedInFolder(string folder)
    {
        string prefix = folder.TrimEnd('\\', '/') + "\\";
        var found = new List<FoundProcess>();
        Process[] all;
        try
        {
            all = Process.GetProcesses();
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
        {
            return found;
        }

        foreach (Process process in all)
        {
            using (process)
            {
                try
                {
                    if (process.MainWindowHandle != 0
                        && process.MainModule?.FileName is { } path
                        && path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                        && Describe(process, system: null) is { } described)
                    {
                        found.Add(described);
                    }
                }
                catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or NotSupportedException)
                {
                    // Runs as administrator or is gone: not found by folder.
                }
            }
        }

        return found;
    }

    public IReadOnlyList<FoundProcess> WindowedDescendantsOf(int processId)
    {
        var found = new List<FoundProcess>();
        if (processId <= 0)
        {
            return found;
        }

        IReadOnlyList<SystemProcess> system = SystemProcessList.Read();
        foreach (int id in ProcessTree.DescendantsOf(processId))
        {
            try
            {
                using Process child = Process.GetProcessById(id);
                if (child.MainWindowHandle != 0 && Describe(child, system) is { } described)
                {
                    found.Add(described);
                }
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
            {
                // Ended since the snapshot, or out of reach.
            }
        }

        return found;
    }

    public IReadOnlyList<FoundProcess> ByName(IReadOnlyList<string> processNames)
    {
        var found = new List<FoundProcess>();
        IReadOnlyList<SystemProcess>? system = null;
        foreach (string name in processNames)
        {
            Process[] matches;
            try
            {
                matches = Process.GetProcessesByName(name);
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
            {
                continue;
            }

            foreach (Process process in matches)
            {
                using (process)
                {
                    try
                    {
                        system ??= SystemProcessList.Read();
                        if (Describe(process, system) is { } described)
                        {
                            found.Add(described);
                        }
                    }
                    catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
                    {
                        // Ended since the list: not found.
                    }
                }
            }
        }

        return found;
    }

    /// <summary>The program as the app identifies it; one that cannot be opened (administrator) is
    /// named from the system's process list.</summary>
    private static FoundProcess? Describe(Process process, IReadOnlyList<SystemProcess>? system)
    {
        nint window = 0;
        try
        {
            window = process.MainWindowHandle;
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
        {
            // No window to report.
        }

        if (WindowsProcessController.TryIdentify(process) is { } identity)
        {
            return new FoundProcess(identity, window, Elevated: false);
        }

        SystemProcess? listed = SystemProcessList.Find(system ?? SystemProcessList.Read(), process.Id);
        return listed is { } entry ? new FoundProcess(entry.ToIdentity(), window, Elevated: true) : null;
    }
}

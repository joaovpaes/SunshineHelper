using System.Diagnostics;
using System.Runtime.InteropServices;
using SunshineHelper.Infrastructure.CloseGame;

namespace SunshineHelper.Infrastructure.Fps;

/// <summary>
/// Starts RTSS without administrator through the scheduled task RTSS itself registers with "Start with
/// Windows" (E27b, addendum E27 of docs/adr/0015-overlay-pelo-controle.md). The app creates and
/// changes nothing: it only runs that task, and only when it runs the installed <c>RTSS.exe</c>.
/// </summary>
public static class RtssStartTask
{
    private const string TaskName = "RTSS";
    private const string ExecutableName = "RTSS.exe";

    public static bool IsRunning()
    {
        var processes = Process.GetProcessesByName("RTSS");
        foreach (var process in processes)
        {
            process.Dispose();
        }

        // The test hook's RTSS is a folder: it counts as running, the real task is never touched.
        return processes.Length > 0 || RtssInstallLocator.FakeDirectory is not null;
    }

    public static bool CanStart() => Use(run: false);

    public static bool Start() => Use(run: true);

    /// <summary>Whether <paramref name="action"/>, the task's program, is the RTSS installed in
    /// <paramref name="directory"/>.</summary>
    public static bool IsRtss(string? action, string? directory) =>
        action is not null
        && directory is not null
        && string.Equals(
            Path.GetFullPath(action.Trim('"')),
            Path.GetFullPath(Path.Combine(directory, ExecutableName)),
            StringComparison.OrdinalIgnoreCase);

    private static bool Use(bool run)
    {
        object? service = null;
        object? folder = null;
        object? task = null;
        object? definition = null;
        try
        {
            service = ElevatedCloseTaskReader.Connect();
            if (service is null)
            {
                return false;
            }

            folder = ((dynamic)service).GetFolder("\\");
            task = ((dynamic)folder!).GetTask(TaskName);
            definition = ((dynamic)task!).Definition;
            if (!IsRtss(ElevatedCloseTaskReader.ActionPath(definition!), RtssInstallLocator.FindInstallDirectory()))
            {
                return false;
            }

            if (run)
            {
                ((dynamic)task).Run(null);
            }

            return true;
        }
        catch (Exception ex) when (ex is COMException or UnauthorizedAccessException or IOException or ArgumentException or NotSupportedException)
        {
            // A missing task raises FileNotFoundException: either way it cannot be used.
            return false;
        }
        finally
        {
            foreach (var item in new[] { definition, task, folder, service })
            {
                if (item is not null)
                {
                    Marshal.FinalReleaseComObject(item);
                }
            }
        }
    }
}

using System.ComponentModel;
using System.Diagnostics;
using SunshineHelper.Application.Playnite;

namespace SunshineHelper.Infrastructure.Playnite;

/// <summary>The main window of a running process, by name (D-OVERLAY-PLAYNITE-ENTRADA). Reads the process list: call it
/// off the UI thread.</summary>
public sealed class WindowsPlayniteWindowFinder : IPlayniteWindowFinder
{
    public nint MainWindow(IReadOnlyList<string> processNames)
    {
        ArgumentNullException.ThrowIfNull(processNames);

        foreach (string name in processNames)
        {
            Process[] processes = Process.GetProcessesByName(name);
            try
            {
                foreach (Process process in processes)
                {
                    nint window = Window(process);
                    if (window != 0)
                    {
                        return window;
                    }
                }
            }
            finally
            {
                foreach (Process process in processes)
                {
                    process.Dispose();
                }
            }
        }

        return 0;
    }

    private static nint Window(Process process)
    {
        try
        {
            return process.MainWindowHandle;
        }
        catch (InvalidOperationException)
        {
            return 0; // It ended meanwhile.
        }
        catch (Win32Exception)
        {
            return 0;
        }
    }
}

using System.ComponentModel;
using System.Diagnostics;
using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.Infrastructure.DesktopWindows;

/// <summary>Opens Windows' Task Manager for the person (CE5, docs/adr/0070-modo-desktop-para-corrigir-erros.md). Windows makes it an
/// administrator by itself: the app asks for nothing and runs nothing as administrator (P4).</summary>
public sealed class WindowsTaskManager(IDiagnosticLog log)
{
    /// <summary>False when Windows did not open it (blocked on this PC, or the person refused the permission).</summary>
    public bool Open()
    {
        // The full path: a file with the same name in another folder never runs in its place.
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "Taskmgr.exe")) { UseShellExecute = true };
        try
        {
            using Process? opened = Process.Start(start);
            log.Write(DiagnosticLevel.Info, "desktop", DiagnosticEvents.DesktopModeChanged, "desktop mode: Task Manager asked for");
            return true;
        }
        catch (Win32Exception ex)
        {
            log.Write(DiagnosticLevel.Warning, "desktop", DiagnosticEvents.DesktopModeRefused, "desktop mode: Windows did not open the Task Manager (error " + ex.NativeErrorCode.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")");
            return false;
        }
    }
}

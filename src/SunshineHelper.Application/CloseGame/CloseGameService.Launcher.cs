using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.CloseGame;

/// <summary>Back to the launcher after a game closed.</summary>
public sealed partial class CloseGameService
{
    private void ReturnToLauncher(AppSettings settings)
    {
        if (!settings.Controller.CloseGame.ReturnToLauncher || settings.Launcher.ProcessNames.Count == 0)
        {
            return;
        }

        IReadOnlyList<ProcessIdentity> launchers = _processes.FindByNames(settings.Launcher.ProcessNames);
        if (launchers.Count == 0)
        {
            return;
        }

        bool front = _windows.BringToFront(launchers[0]);
        _log.Write(
            DiagnosticLevel.Info,
            Area,
            DiagnosticEvents.CloseLauncherToFront,
            front
                ? "brought '" + launchers[0].Name + "' to the front"
                : "could not bring '" + launchers[0].Name + "' to the front (it may already be in front)");

        // After a resolution change in the middle of the stream, the launcher can come back the
        // size of a maximized window, shifted by its border; the taskbar then stays over it.
        switch (_windows.FitToMonitor(launchers[0]))
        {
            case LauncherFit.Fitted:
                _log.Write(
                    DiagnosticLevel.Info,
                    Area,
                    DiagnosticEvents.CloseLauncherToFront,
                    "fitted '" + launchers[0].Name + "' to its monitor (it was full-screen sized but shifted, which leaves the taskbar over it)");
                break;
            case LauncherFit.Failed:
                _log.Write(
                    DiagnosticLevel.Warning,
                    Area,
                    DiagnosticEvents.CloseLauncherToFront,
                    "'" + launchers[0].Name + "' does not cover its monitor and could not be fitted to it; the taskbar may stay over it");
                break;
            default:
                break;
        }

        // Diagnostic: with the resolution changed during the stream, the taskbar has been seen
        // staying over the launcher; this is what Windows sees right after it came back.
        string? layout = _windows.DescribeWindowLayout(launchers[0]);
        if (layout is not null)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CloseLauncherToFront, "launcher layout: " + layout);
        }
    }
}

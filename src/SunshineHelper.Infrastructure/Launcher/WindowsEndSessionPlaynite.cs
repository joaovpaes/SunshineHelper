using System.ComponentModel;
using System.Diagnostics;
using SunshineHelper.Application.CloseGame;

namespace SunshineHelper.Infrastructure.Launcher;

/// <summary><see cref="IEndSessionPlaynite"/> over Windows (docs/adr/0068-encerrar-sessao-pelo-overlay.md).</summary>
public sealed class WindowsEndSessionPlaynite : IEndSessionPlaynite
{
    internal const string GateProcessName = "SunshineHelper.LaunchWait";

    private static readonly string[] _playniteNames = ["Playnite.FullscreenApp", WindowsPlayniteRestartProbe.DesktopProcessName];

    public bool GateRunning() => WindowsPlayniteRestartProbe.IsRunningInThisSession(GateProcessName);

    public bool PlayniteRunning() => Array.Exists(_playniteNames, WindowsPlayniteRestartProbe.IsRunningInThisSession);

    public string? RequestShutdown()
    {
        try
        {
            if (RunningProgram() is not { } program)
            {
                return nameof(FileNotFoundException);
            }

            // Playnite hands the option over to the copy already open, which quits by itself.
            var info = new ProcessStartInfo(program) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(program)! };
            info.ArgumentList.Add("--shutdown");
            using Process? started = Process.Start(info);
            return null;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            return ex.GetType().Name;
        }
    }

    public bool ReleaseGate() => LaunchWaitRelease.Signal();

    /// <summary>The program file of the Playnite open in this Windows session.</summary>
    private static string? RunningProgram()
    {
        using Process own = Process.GetCurrentProcess();
        string? program = null;
        foreach (Process process in _playniteNames.SelectMany(Process.GetProcessesByName))
        {
            using (process)
            {
                if (program is null && process.SessionId == own.SessionId)
                {
                    program = process.MainModule?.FileName;
                }
            }
        }

        return program;
    }
}

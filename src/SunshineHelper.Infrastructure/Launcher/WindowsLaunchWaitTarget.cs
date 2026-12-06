using System.ComponentModel;
using System.Diagnostics;
using SunshineHelper.Application.Launcher;

namespace SunshineHelper.Infrastructure.Launcher;

/// <summary>
/// <see cref="ILaunchWaitTarget"/> over Windows' process list. This file is also compiled into
/// SunshineHelper.LaunchWait by link, so it depends only on the framework and the Application layer.
/// </summary>
public sealed class WindowsLaunchWaitTarget(string program, IReadOnlyList<string> arguments) : ILaunchWaitTarget
{
    public string Name { get; } = Path.GetFileName(program);

    public bool IsRunning()
    {
        using Process own = Process.GetCurrentProcess();
        Process[] found = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(program));
        bool running = false;
        foreach (Process process in found)
        {
            using (process)
            {
                running |= process.SessionId == own.SessionId;
            }
        }

        return running;
    }

    public string? Start()
    {
        // The working directory is inherited: it is the one Sunshine set for the app.
        var info = new ProcessStartInfo(program) { UseShellExecute = false };
        foreach (string argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        try
        {
            using Process? started = Process.Start(info);
            return null;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            // The system's text may carry the full path; the log redacts the user name in it.
            return ex.Message;
        }
    }
}

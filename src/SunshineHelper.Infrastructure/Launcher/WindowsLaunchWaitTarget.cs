using System.ComponentModel;
using System.Diagnostics;
using SunshineHelper.Application.Launcher;

namespace SunshineHelper.Infrastructure.Launcher;

/// <summary>
/// <see cref="ILaunchWaitTarget"/> over Windows' process list. This file is also compiled into
/// SunshineHelper.LaunchWait by link, so it depends only on the framework and the Application layer.
/// </summary>
public sealed class WindowsLaunchWaitTarget(string program, IReadOnlyList<string> arguments) : ILaunchWaitTarget, IDisposable
{
    /// <summary>Every copy started or seen, kept open until the gate leaves. After its automatic backup Playnite opens itself
    /// again and ends, and Windows only says who started a process that ended while some program keeps it open. Without that, an
    /// administrator game opened by the second copy no longer leads to Sunshine, and the administrator helper refuses it
    /// (docs/adr/0017-fechar-jogo-de-administrador.md, section 9). An id is never reused while its process is open.</summary>
    private readonly Dictionary<int, Process> _kept = [];

    public string Name { get; } = Path.GetFileName(program);

    public bool IsRunning()
    {
        using Process own = Process.GetCurrentProcess();
        Process[] found = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(program));
        bool running = false;
        foreach (Process process in found)
        {
            bool ours = process.SessionId == own.SessionId;
            running |= ours;
            if (!ours || !Keep(process))
            {
                process.Dispose();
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
            if (Process.Start(info) is { } started && !Keep(started))
            {
                started.Dispose();
            }

            return null;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            // The system's text may carry the full path; the log redacts the user name in it.
            return ex.Message;
        }
    }

    public void Dispose()
    {
        foreach (Process process in _kept.Values)
        {
            process.Dispose();
        }

        _kept.Clear();
    }

    /// <summary>Whether <paramref name="process"/> is now kept; false when it already was or could not be opened.</summary>
    private bool Keep(Process process)
    {
        if (_kept.ContainsKey(process.Id))
        {
            return false;
        }

        try
        {
            // Reading the handle is what opens a process found in the list.
            _ = process.SafeHandle;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            // It ended just now, or runs as administrator: only the help for administrator games is lost.
            return false;
        }

        _kept.Add(process.Id, process);
        return true;
    }
}

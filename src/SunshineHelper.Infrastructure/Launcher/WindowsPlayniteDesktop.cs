using System.ComponentModel;
using System.Diagnostics;
using SunshineHelper.Application.Playnite;

namespace SunshineHelper.Infrastructure.Launcher;

/// <summary><see cref="IPlayniteDesktop"/> over Windows: the mark is the file written by
/// <see cref="WindowsPlayniteRestartProbe.MarkDesktopClosed"/>, holding desktop Playnite's path.</summary>
public sealed class WindowsPlayniteDesktop(string? markPath = null) : IPlayniteDesktop
{
    private const string FullscreenProcessName = "Playnite.FullscreenApp";

    private readonly string _markPath = markPath ?? WindowsPlayniteRestartProbe.DefaultDesktopMarkPath;

    public PlayniteDesktopMark? ReadMark()
    {
        try
        {
            if (!File.Exists(_markPath))
            {
                return null;
            }

            string program = File.ReadAllText(_markPath).Trim();
            DateTime turnedOn = DateTime.UtcNow - TimeSpan.FromMilliseconds(Environment.TickCount64);
            return new PlayniteDesktopMark(program, File.GetLastWriteTimeUtc(_markPath) >= turnedOn);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public void DeleteMark()
    {
        try
        {
            File.Delete(_markPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A mark that stays only opens Playnite once more at the next end of session.
        }
    }

    public bool DesktopRunning() => WindowsPlayniteRestartProbe.IsRunningInThisSession(WindowsPlayniteRestartProbe.DesktopProcessName);

    public bool FullscreenRunning() => WindowsPlayniteRestartProbe.IsRunningInThisSession(FullscreenProcessName);

    public string? Start(string program)
    {
        // The mark is a file the user can write: only ever start desktop Playnite from it.
        if (!Path.GetFileName(program).Equals(WindowsPlayniteRestartProbe.DesktopProcessName + ".exe", StringComparison.OrdinalIgnoreCase)
            || !Path.IsPathFullyQualified(program)
            || !File.Exists(program))
        {
            return nameof(FileNotFoundException);
        }

        try
        {
            using Process? started = Process.Start(new ProcessStartInfo(program)
            {
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(program)!,
            });
            return null;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            return ex.GetType().Name;
        }
    }
}

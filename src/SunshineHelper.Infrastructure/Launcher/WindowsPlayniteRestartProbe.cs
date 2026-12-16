using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Domain.Features;

namespace SunshineHelper.Infrastructure.Launcher;

/// <summary>
/// <see cref="IPlayniteRestartProbe"/> over Windows (addendum 8 of
/// docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md). Like <see cref="WindowsLaunchWaitTarget"/>,
/// this file is also compiled into SunshineHelper.LaunchWait by link: no reflection, only the framework.
/// </summary>
public sealed class WindowsPlayniteRestartProbe(string program, string settingsPath, string gameRecordPath, string desktopMarkPath) : IPlayniteRestartProbe
{
    internal const string DesktopProcessName = "Playnite.DesktopApp";

    public static string DefaultSettingsPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SunshineHelper", "settings.json");

    public static string DefaultGameRecordPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SunshineHelper", PlayniteGameRecord.FileName);

    /// <summary>Written here by the gate, read and deleted by the app (<see cref="IPlayniteDesktop"/>).</summary>
    public static string DefaultDesktopMarkPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SunshineHelper", "playnite-desktop-closed.txt");

    public bool SwitchOn() => ReadSwitch(settingsPath, FeatureCatalog.RestartOpenPlayniteKey);

    public bool DesktopSwitchOn() => ReadSwitch(settingsPath, FeatureCatalog.RestartDesktopPlayniteKey);

    /// <summary>Whether <paramref name="key"/> is on: the value in <c>features.flags</c>, or the catalog default when the
    /// file is readable but does not mention it (the app writes only the keys the person changed). A missing or
    /// unreadable file is off.</summary>
    internal static bool ReadSwitch(string settingsPath, string key)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(settingsPath).TrimStart('\uFEFF'));
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (document.RootElement.TryGetProperty("features", out JsonElement features)
                && features.ValueKind == JsonValueKind.Object
                && features.TryGetProperty("flags", out JsonElement flags)
                && flags.ValueKind == JsonValueKind.Object
                && flags.TryGetProperty(key, out JsonElement on))
            {
                return on.ValueKind == JsonValueKind.True;
            }

            return FeatureCatalog.IsOnByDefault(key);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
        {
            return false;
        }
    }

    public bool DesktopOpen() => IsRunningInThisSession(DesktopProcessName);

    public bool GameRunning()
    {
        PlayniteGameRecord? record;
        try
        {
            record = PlayniteGameRecord.TryParse(File.ReadAllText(gameRecordPath));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        if (record is null || record.ProcessId <= 0)
        {
            return false;
        }

        try
        {
            using Process game = Process.GetProcessById(record.ProcessId);
            return !game.HasExited;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return false;
        }
    }

    public string? MarkDesktopClosed()
    {
        string desktop = Path.Combine(Path.GetDirectoryName(program) ?? string.Empty, DesktopProcessName + ".exe");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(desktopMarkPath)!);
            File.WriteAllText(desktopMarkPath, desktop);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return ex.GetType().Name;
        }
    }

    public string? RequestShutdown()
    {
        var info = new ProcessStartInfo(program) { UseShellExecute = false };
        info.ArgumentList.Add("--shutdown");
        try
        {
            using Process? started = Process.Start(info);
            return null;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            return ex.Message;
        }
    }

    internal static bool IsRunningInThisSession(string name)
    {
        using Process own = Process.GetCurrentProcess();
        bool running = false;
        foreach (Process process in Process.GetProcessesByName(name))
        {
            using (process)
            {
                running |= process.SessionId == own.SessionId;
            }
        }

        return running;
    }
}

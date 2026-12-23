using System.ComponentModel;
using System.Diagnostics;
using System.Security;
using System.Text.Json;
using Microsoft.Win32;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Infrastructure.Launcher;

/// <summary>
/// <see cref="ILauncherPrograms"/> over the registry and <see cref="Process"/> (E24). Only the launchers with a silent
/// parameter are looked for (Steam, EA, Battle.net, itch; docs/matriz-launchers.md); the registry and itch's file are only
/// read. The EA, Battle.net and itch places are predicted, not tried on the author's PC (docs/adr/0057).
/// </summary>
public sealed class WindowsLauncherPrograms : ILauncherPrograms
{
    private const string SteamKey = @"Software\Valve\Steam";
    private const string EaKey = @"SOFTWARE\Electronic Arts\EA Desktop";
    private const string BattleNetKey = @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Battle.net";
    private const string RockstarKey = @"SOFTWARE\WOW6432Node\Rockstar Games\Launcher";

    private readonly RegistryKey _user;
    private readonly RegistryKey _machine;
    private readonly string _localAppData;

    public WindowsLauncherPrograms()
        : this(Registry.CurrentUser, Registry.LocalMachine, Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData))
    {
    }

    /// <summary>Other roots, so the reading is tested without touching the real keys and folders.</summary>
    public WindowsLauncherPrograms(RegistryKey user, RegistryKey machine, string localAppData)
    {
        _localAppData = localAppData;
        _user = user;
        _machine = machine;
    }

    public string? PathOf(CurtainLauncher launcher)
    {
        string? path = launcher switch
        {
            CurtainLauncher.Steam => Read(_user, SteamKey, "SteamExe")?.Replace('/', '\\'),
            CurtainLauncher.Ea => Read(_machine, EaKey, "DesktopAppPath"),
            CurtainLauncher.BattleNet => Read(_machine, BattleNetKey, "InstallLocation") is { Length: > 0 } folder
                ? Path.Combine(folder, "Battle.net.exe")
                : null,
            CurtainLauncher.Itch => ItchPath(),
            _ => null,
        };

        return path is not null && Path.IsPathFullyQualified(path) && File.Exists(path) ? path : null;
    }

    public bool Owns(CurtainLauncher launcher, int processId)
    {
        if (launcher != CurtainLauncher.Rockstar || Read(_machine, RockstarKey, "InstallFolder") is not { Length: > 0 } folder)
        {
            return false;
        }

        try
        {
            using Process process = Process.GetProcessById(processId);
            return process.MainModule?.FileName is { } path
                && path.StartsWith(folder.TrimEnd('\\', '/') + "\\", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception or NotSupportedException)
        {
            // Runs as administrator or is gone: its folder is unknown, so it is not taken for the store.
            return false;
        }
    }

    public ProcessIdentity? Start(string path, string arguments)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(arguments);

        try
        {
            using Process? process = Process.Start(new ProcessStartInfo(path, arguments)
            {
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(path) ?? string.Empty,
            });

            return process is null ? null : WindowsProcessController.TryIdentify(process);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            return null;
        }
    }

    /// <summary>Steam writes the id of the running game; 0 when there is none. The others do not report it.</summary>
    public bool IsGameRunning(CurtainLauncher launcher) =>
        launcher == CurtainLauncher.Steam && ReadValue(_user, SteamKey, "RunningAppID") is int appId && appId != 0;

    /// <summary>itch keeps each version in its own folder and says which one is in use in state.json.</summary>
    private string? ItchPath()
    {
        string folder = Path.Combine(_localAppData, "itch");
        try
        {
            using JsonDocument state = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "state.json")));
            return state.RootElement.ValueKind == JsonValueKind.Object
                && state.RootElement.TryGetProperty("current", out JsonElement current)
                && current.ValueKind == JsonValueKind.String
                    ? Path.Combine(folder, "app-" + current.GetString(), "itch.exe")
                    : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return null;
        }
    }

    private static string? Read(RegistryKey root, string subKey, string name) => ReadValue(root, subKey, name) as string;

    private static object? ReadValue(RegistryKey root, string subKey, string name)
    {
        try
        {
            using RegistryKey? key = root.OpenSubKey(subKey);
            return key?.GetValue(name);
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
        {
            return null;
        }
    }
}

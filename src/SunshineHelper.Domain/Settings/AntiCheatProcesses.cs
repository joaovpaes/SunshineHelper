namespace SunshineHelper.Domain.Settings;

/// <summary>
/// Names of well-known anti-cheat programs. The app never freezes one of them, not even when
/// Playnite points at it (docs/adr/0029-overlay-congela-antes-de-aparecer.md): a frozen anti-cheat can
/// get the player banned or the game closed. Compared after <see cref="LauncherSettings.NormalizeName"/>,
/// ignoring case. A game protected by anti-cheat is a different matter: Windows refuses to freeze
/// it and the pause reports that as a failure, which is already handled.
/// </summary>
public static class AntiCheatProcesses
{
    public static IReadOnlySet<string> Names { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "EasyAntiCheat",
        "EasyAntiCheat_EOS",
        "EasyAntiCheat_Launcher",
        "BEService",
        "BEService_x64",
        "BEDaisy",
        "vgc",
        "vgtray",
        "FACEITClient",
    };

    /// <summary>Whether <paramref name="processName"/> (with or without <c>.exe</c>) is one of them.</summary>
    public static bool Contains(string processName)
    {
        ArgumentNullException.ThrowIfNull(processName);
        return Names.Contains(LauncherSettings.NormalizeName(processName));
    }
}

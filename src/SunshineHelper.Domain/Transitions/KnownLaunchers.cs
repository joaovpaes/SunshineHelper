namespace SunshineHelper.Domain.Transitions;

/// <summary>A store's program the curtain knows.</summary>
public enum CurtainLauncher
{
    Steam,
    Xbox,
    Gog,
    Ea,
    Ubisoft,
    Epic,
    BattleNet,
    Riot,

    /// <summary>CD Projekt RED's launcher (REDlauncher).</summary>
    Red,
    Rockstar,
    Amazon,
    Itch,
    HoYoPlay,
}

/// <summary>
/// The processes of the stores' programs (E23, docs/adr/0034-transicoes-sem-windows.md). Their windows come to the front on the
/// way to a game, and Playnite's record can point at one of them: they are never the game. The curtain minimizes them, never
/// closes them.
/// </summary>
public static class KnownLaunchers
{
    private static readonly Dictionary<string, CurtainLauncher> _processes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["steam"] = CurtainLauncher.Steam,
        ["steamwebhelper"] = CurtainLauncher.Steam,
        ["gamingservicesui"] = CurtainLauncher.Xbox,
        ["XboxPcApp"] = CurtainLauncher.Xbox,
        ["GalaxyClient"] = CurtainLauncher.Gog,
        ["EADesktop"] = CurtainLauncher.Ea,
        ["EALauncher"] = CurtainLauncher.Ea,
        ["upc"] = CurtainLauncher.Ubisoft,
        ["UbisoftConnect"] = CurtainLauncher.Ubisoft,
        ["EpicGamesLauncher"] = CurtainLauncher.Epic,
        ["Battle.net"] = CurtainLauncher.BattleNet,
        ["Riot Client"] = CurtainLauncher.Riot,
        ["RiotClientServices"] = CurtainLauncher.Riot,
        ["RiotClientUx"] = CurtainLauncher.Riot,
        ["RiotClientUxRender"] = CurtainLauncher.Riot,
        ["REDlauncher"] = CurtainLauncher.Red,
        ["REDupdater"] = CurtainLauncher.Red,
        ["Amazon Games"] = CurtainLauncher.Amazon,
        ["Amazon Games UI"] = CurtainLauncher.Amazon,
        ["itch"] = CurtainLauncher.Itch,
        ["HYP"] = CurtainLauncher.HoYoPlay,
    };

    /// <summary>Names a store uses but many games use too: the program's folder decides (E24d).</summary>
    private static readonly Dictionary<string, CurtainLauncher> _sharedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Launcher"] = CurtainLauncher.Rockstar,
        ["LauncherPatcher"] = CurtainLauncher.Rockstar,
    };

    /// <summary>The names only this store uses.</summary>
    public static IReadOnlyList<string> ProcessNamesOf(CurtainLauncher launcher) =>
        [.. _processes.Where(pair => pair.Value == launcher).Select(pair => pair.Key)];

    /// <summary>The store a process belongs to; null when the name alone does not say it.</summary>
    public static CurtainLauncher? Of(string processName) =>
        _processes.TryGetValue(processName, out CurtainLauncher launcher) ? launcher : null;

    /// <summary>The store that may own a process with a name games also use; null when no store uses the name.</summary>
    public static CurtainLauncher? CandidateOf(string processName) =>
        _sharedNames.TryGetValue(processName, out CurtainLauncher launcher) ? launcher : null;
}

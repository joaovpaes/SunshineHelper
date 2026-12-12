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
    };

    public static bool Contains(string processName) => _processes.ContainsKey(processName);

    public static IReadOnlyList<string> ProcessNamesOf(CurtainLauncher launcher) =>
        [.. _processes.Where(pair => pair.Value == launcher).Select(pair => pair.Key)];

    /// <summary>The store a process belongs to; null when it is not one.</summary>
    public static CurtainLauncher? Of(string processName) =>
        _processes.TryGetValue(processName, out CurtainLauncher launcher) ? launcher : null;
}

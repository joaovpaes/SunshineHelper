namespace SunshineHelper.Domain.Transitions;

/// <summary>
/// The processes of the stores' programs (E23, docs/adr/0034-transicoes-sem-windows.md). Their windows come to the front on the
/// way to a game, and Playnite's record can point at one of them: they are never the game.
/// </summary>
public static class KnownLaunchers
{
    private static readonly HashSet<string> _processes = new(StringComparer.OrdinalIgnoreCase)
    {
        "steam",
        "steamwebhelper",
        "gamingservicesui",
        "XboxPcApp",
        "GalaxyClient",
        "EADesktop",
        "EALauncher",
        "upc",
        "UbisoftConnect",
        "EpicGamesLauncher",
        "Battle.net",
    };

    public static bool Contains(string processName) => _processes.Contains(processName);
}

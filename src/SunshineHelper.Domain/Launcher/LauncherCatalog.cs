using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Domain.Launcher;

/// <summary>Whether a launcher was tried on the author's PC or only predicted (docs/adr/0057).</summary>
public enum LauncherTestState
{
    Tested,
    Predicted,
}

/// <summary>The class of the launcher matrix (docs/matriz-launchers.md, "Regra de classe").</summary>
public enum LauncherClass
{
    /// <summary>S: a reliable silent-start parameter and no window at the front.</summary>
    Silent,

    /// <summary>X: no reliable parameter; only the curtain covers it.</summary>
    CurtainOnly,

    /// <summary>I: conflicting or single-source reports; treated as <see cref="CurtainOnly"/>.</summary>
    Uncertain,
}

/// <summary>
/// One launcher of the matrix. <paramref name="Id"/> is the key in <c>launcher.silentOpen</c>;
/// <paramref name="SilentArguments"/> null means it is never opened by the app;
/// <paramref name="GracefulExitArguments"/> null means the app never closes it;
/// <paramref name="WaitsForPlay"/> means the game only starts after someone presses Play in its window, so the curtain
/// asks at once instead of minimizing it (E24d).
/// </summary>
public sealed record LauncherEntry(
    CurtainLauncher Launcher,
    string Id,
    LauncherTestState State,
    LauncherClass Class,
    string? SilentArguments,
    string? GracefulExitArguments,
    bool SilentOpenByDefault,
    bool WaitsForPlay = false);

/// <summary>
/// What the app knows about each launcher (E24, docs/adr/0034-transicoes-sem-windows.md addendum E24, docs/adr/0057).
/// Only Steam opens silently by default; only Steam and itch have a graceful exit the app uses. The predicted ones with a
/// parameter keep it so the person can turn them on; the sources are in docs/matriz-launchers.md.
/// </summary>
public static class LauncherCatalog
{
    public static IReadOnlyList<LauncherEntry> All { get; } =
    [
        new(CurtainLauncher.Steam, "steam", LauncherTestState.Tested, LauncherClass.Silent, "-silent", "-shutdown", SilentOpenByDefault: true),
        new(CurtainLauncher.Xbox, "xbox", LauncherTestState.Tested, LauncherClass.CurtainOnly, null, null, SilentOpenByDefault: false),
        // GOG's reported parameter starts one game, not the launcher: no silent start.
        new(CurtainLauncher.Gog, "gog", LauncherTestState.Predicted, LauncherClass.Uncertain, null, null, SilentOpenByDefault: false),
        new(CurtainLauncher.Ea, "ea", LauncherTestState.Predicted, LauncherClass.Uncertain, "--silent", null, SilentOpenByDefault: false),
        new(CurtainLauncher.Ubisoft, "ubisoft", LauncherTestState.Predicted, LauncherClass.Uncertain, null, null, SilentOpenByDefault: false),
        new(CurtainLauncher.Epic, "epic", LauncherTestState.Predicted, LauncherClass.Uncertain, null, null, SilentOpenByDefault: false),
        new(CurtainLauncher.BattleNet, "battlenet", LauncherTestState.Predicted, LauncherClass.Uncertain, "--autostarted", null, SilentOpenByDefault: false),
        new(CurtainLauncher.Riot, "riot", LauncherTestState.Predicted, LauncherClass.CurtainOnly, null, null, SilentOpenByDefault: false, WaitsForPlay: true),
        new(CurtainLauncher.Red, "red", LauncherTestState.Predicted, LauncherClass.CurtainOnly, null, null, SilentOpenByDefault: false, WaitsForPlay: true),
        new(CurtainLauncher.Rockstar, "rockstar", LauncherTestState.Predicted, LauncherClass.Uncertain, null, null, SilentOpenByDefault: false),
        new(CurtainLauncher.Amazon, "amazon", LauncherTestState.Predicted, LauncherClass.Uncertain, null, null, SilentOpenByDefault: false),
        // Both parameters are in itch's own documentation; its window at the start of a game was not seen yet.
        new(CurtainLauncher.Itch, "itch", LauncherTestState.Predicted, LauncherClass.Uncertain, "--hidden", "--shutdown", SilentOpenByDefault: false),
        new(CurtainLauncher.HoYoPlay, "hoyoplay", LauncherTestState.Predicted, LauncherClass.Uncertain, null, null, SilentOpenByDefault: false),
    ];

    public static LauncherEntry Of(CurtainLauncher launcher) => All.First(entry => entry.Launcher == launcher);

    /// <summary>The entry for a <c>launcher.silentOpen</c> key; null when the key is unknown.</summary>
    public static LauncherEntry? ById(string id) =>
        All.FirstOrDefault(entry => string.Equals(entry.Id, id, StringComparison.OrdinalIgnoreCase));
}

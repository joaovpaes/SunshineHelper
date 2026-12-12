using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Domain.Launcher;

/// <summary>
/// Which launchers the app opens silently when a session starts (E24, addendum E24 of
/// docs/adr/0034-transicoes-sem-windows.md): turned on (the person's choice, else the catalog default), with a silent
/// parameter, installed and not already running. A launcher the person already had open is never touched.
/// </summary>
public static class SilentLaunchRule
{
    public static IReadOnlyList<CurtainLauncher> ToOpen(
        IReadOnlyCollection<CurtainLauncher> installed,
        IReadOnlyCollection<CurtainLauncher> running,
        IReadOnlyDictionary<string, bool> choices)
    {
        ArgumentNullException.ThrowIfNull(installed);
        ArgumentNullException.ThrowIfNull(running);
        ArgumentNullException.ThrowIfNull(choices);

        return
        [
            .. installed
                .Distinct()
                .Where(launcher => !running.Contains(launcher))
                .Where(launcher => LauncherCatalog.Of(launcher).SilentArguments is not null)
                .Where(launcher => IsOn(launcher, choices)),
        ];
    }

    /// <summary>The person's choice in <c>launcher.silentOpen</c>, else the catalog default.</summary>
    public static bool IsOn(CurtainLauncher launcher, IReadOnlyDictionary<string, bool> choices)
    {
        ArgumentNullException.ThrowIfNull(choices);

        LauncherEntry entry = LauncherCatalog.Of(launcher);
        foreach ((string id, bool on) in choices)
        {
            if (string.Equals(id, entry.Id, StringComparison.OrdinalIgnoreCase))
            {
                return on;
            }
        }

        return entry.SilentOpenByDefault;
    }
}

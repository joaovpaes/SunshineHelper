using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Domain.Launcher;

/// <summary>What the app does with a store, in one line of the "Game stores" card.</summary>
public enum StoreDetail
{
    /// <summary>Opened silently and asked to quit <see cref="LauncherCloseRule.Delay"/> after the stream.</summary>
    ClosesAfter,

    /// <summary>Opened silently and left open: it has no known graceful exit.</summary>
    StaysOpen,

    /// <summary>Has a switch, but its program was not found.</summary>
    NotFound,

    /// <summary>Never opened by the app; its window waits for Play, so the curtain asks about it.</summary>
    WaitsForPlay,

    /// <summary>Never opened by the app; the curtain covers its window.</summary>
    CurtainOnly,
}

/// <summary>One row of the "Game stores" card. <paramref name="On"/> is the choice, even when the store is not installed or
/// the main switch is off.</summary>
public sealed record StoreRow(CurtainLauncher Launcher, bool HasSwitch, bool Installed, bool On, bool Predicted, StoreDetail Detail);

/// <summary>
/// The "Game stores" card of the General screen (E24d, docs/adr/0057 addendum): one row per store of
/// <see cref="LauncherCatalog"/>, the ones with a switch first. Only those are looked for on the PC, so only they can be
/// "not found".
/// </summary>
public static class StoreList
{
    public static IReadOnlyList<StoreRow> Rows(
        IReadOnlyCollection<CurtainLauncher> installed,
        IReadOnlyDictionary<string, bool> choices)
    {
        ArgumentNullException.ThrowIfNull(installed);
        ArgumentNullException.ThrowIfNull(choices);

        return
        [
            .. LauncherCatalog.All
                .OrderBy(entry => entry.SilentArguments is null)
                .Select(entry => new StoreRow(
                    entry.Launcher,
                    HasSwitch: entry.SilentArguments is not null,
                    Installed: installed.Contains(entry.Launcher),
                    On: SilentLaunchRule.IsOn(entry.Launcher, choices),
                    Predicted: entry.State == LauncherTestState.Predicted,
                    DetailOf(entry, installed.Contains(entry.Launcher)))),
        ];
    }

    /// <summary>The choices with this store changed; a key of the same store written another way is replaced.</summary>
    public static IReadOnlyDictionary<string, bool> Choose(IReadOnlyDictionary<string, bool> choices, CurtainLauncher launcher, bool on)
    {
        ArgumentNullException.ThrowIfNull(choices);

        string id = LauncherCatalog.Of(launcher).Id;
        return new Dictionary<string, bool>(choices.Where(choice => !string.Equals(choice.Key, id, StringComparison.OrdinalIgnoreCase)))
        {
            [id] = on,
        };
    }

    private static StoreDetail DetailOf(LauncherEntry entry, bool installed) =>
        entry.SilentArguments is null
            ? (entry.WaitsForPlay ? StoreDetail.WaitsForPlay : StoreDetail.CurtainOnly)
            : !installed ? StoreDetail.NotFound
            : entry.GracefulExitArguments is null ? StoreDetail.StaysOpen
            : StoreDetail.ClosesAfter;
}

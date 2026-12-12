using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Domain.Launcher;

/// <summary>A launcher the app opened, to be asked to quit at <paramref name="Due"/>.</summary>
public sealed record PendingLauncherClose(CurtainLauncher Launcher, DateTimeOffset Due);

/// <summary>What happens at the end of a session to the launchers the app opened.</summary>
public sealed record LauncherCloseSchedule(IReadOnlyList<PendingLauncherClose> Pending, IReadOnlyList<CurtainLauncher> LeftOpen);

public enum LauncherCloseDecision
{
    /// <summary>The delay is not over yet.</summary>
    Wait,

    /// <summary>Ask the launcher to quit with its graceful exit; never end the process.</summary>
    Close,

    /// <summary>A new session started: it owns the launcher now and closes it at its own end.</summary>
    HandOverToSession,

    /// <summary>The launcher is gone already (the person closed it): nothing to do.</summary>
    Drop,
}

/// <summary>
/// When the launchers the app opened are closed (E24, addendum E24 of docs/adr/0034-transicoes-sem-windows.md): only
/// with a known graceful exit, and only <see cref="Delay"/> after the session ends, so cloud saves can finish. One
/// without a graceful exit stays open.
/// </summary>
public static class LauncherCloseRule
{
    public static TimeSpan Delay { get; } = TimeSpan.FromMinutes(5);

    public static LauncherCloseSchedule Schedule(IReadOnlyCollection<CurtainLauncher> openedByApp, DateTimeOffset sessionEnd)
    {
        ArgumentNullException.ThrowIfNull(openedByApp);

        List<PendingLauncherClose> pending = [];
        List<CurtainLauncher> leftOpen = [];
        foreach (CurtainLauncher launcher in openedByApp.Distinct())
        {
            if (LauncherCatalog.Of(launcher).GracefulExitArguments is null)
            {
                leftOpen.Add(launcher);
            }
            else
            {
                pending.Add(new PendingLauncherClose(launcher, sessionEnd + Delay));
            }
        }

        return new LauncherCloseSchedule(pending, leftOpen);
    }

    public static LauncherCloseDecision Decide(PendingLauncherClose close, DateTimeOffset now, bool sessionActive, bool stillRunning)
    {
        ArgumentNullException.ThrowIfNull(close);

        if (!stillRunning)
        {
            return LauncherCloseDecision.Drop;
        }

        if (sessionActive)
        {
            return LauncherCloseDecision.HandOverToSession;
        }

        return now >= close.Due ? LauncherCloseDecision.Close : LauncherCloseDecision.Wait;
    }
}

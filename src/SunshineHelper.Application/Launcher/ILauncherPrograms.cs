using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Application.Launcher;

/// <summary>What <see cref="SilentLaunchersModule"/> needs to know and do about the stores' programs (E24), kept behind
/// an interface so the policy is tested without Windows. Nothing here ever ends a process.</summary>
public interface ILauncherPrograms
{
    /// <summary>Full path of the launcher's program; null when it is not installed or the app cannot find it.
    /// Read-only (P8).</summary>
    string? PathOf(CurtainLauncher launcher);

    /// <summary>Whether the running program is the launcher's own, by its folder: for a name that games also use
    /// (<see cref="KnownLaunchers.CandidateOf"/>). False when the folder cannot be read.</summary>
    bool Owns(CurtainLauncher launcher, int processId);

    /// <summary>Starts the program without waiting for it; null when Windows could not start it.</summary>
    ProcessIdentity? Start(string path, string arguments);

    /// <summary>True when the launcher reports a game running: asking it to quit then could close the game.</summary>
    bool IsGameRunning(CurtainLauncher launcher);
}

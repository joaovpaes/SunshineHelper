using SunshineHelper.Application.Launcher;

namespace SunshineHelper.Application.Pause;

/// <summary>A running program the Playnite record points at.</summary>
/// <param name="Process">Id, name and start time.</param>
/// <param name="Window">Its visible main window; 0 when it has none.</param>
/// <param name="Elevated">True when it runs as administrator (reached only through the scheduled task).</param>
public sealed record FoundProcess(ProcessIdentity Process, nint Window, bool Elevated);

/// <summary>
/// What <see cref="PauseTargetResolver"/> needs to know about running programs (ROADMAP Q2a):
/// find the game by what Playnite says about it, without looking at the window in front.
/// Every method only reads; it never throws (a program that cannot be read is left out).
/// </summary>
public interface IGameProcessSearch
{
    /// <summary>The program with this id, or null when it is not running.</summary>
    FoundProcess? Find(int processId);

    /// <summary>The programs with a visible main window whose executable is inside <paramref name="folder"/>.</summary>
    IReadOnlyList<FoundProcess> WindowedInFolder(string folder);

    /// <summary>The programs with a visible main window started by <paramref name="processId"/>
    /// (children and their children).</summary>
    IReadOnlyList<FoundProcess> WindowedDescendantsOf(int processId);

    /// <summary>The running programs with one of these names (as Windows lists them, without
    /// <c>.exe</c>), window or not: the launcher the user named (ROADMAP Q3b).</summary>
    IReadOnlyList<FoundProcess> ByName(IReadOnlyList<string> processNames);
}

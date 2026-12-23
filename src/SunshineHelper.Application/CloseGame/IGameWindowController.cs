using SunshineHelper.Application.Launcher;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.CloseGame;

/// <summary>What the foreground window lookup found.</summary>
public enum ForegroundStatus
{
    /// <summary>No window is in the foreground (the desktop, a locked screen).</summary>
    None,

    /// <summary>A window and the process that owns it.</summary>
    Found,

    /// <summary>A window whose process could not be identified at all (not even from the
    /// system's process list).</summary>
    NotInspectable,

    /// <summary>A window of a program that runs as administrator. The app cannot open it, but
    /// identified it (PID, name and start time) from the system's process list; it is closed
    /// through the scheduled task (docs/adr/0017-fechar-jogo-de-administrador.md).</summary>
    Elevated,
}

/// <summary>The window in the foreground and its process, when the process could be
/// identified (docs/adr/0016-fechar-jogo-pelo-controle.md, "Quem é o alvo").</summary>
public sealed record ForegroundWindow(ForegroundStatus Status, ProcessIdentity? Process = null, nint Window = 0)
{
    public static ForegroundWindow Nothing { get; } = new(ForegroundStatus.None);
}

/// <summary>A process and its visible main window.</summary>
public sealed record WindowedProcess(ProcessIdentity Process, nint Window);

/// <summary>The programs a launcher started that show a window, for the case where the
/// launcher keeps the foreground while its game is on screen
/// (docs/adr/0016-fechar-jogo-pelo-controle.md, "Quem é o alvo").</summary>
/// <param name="Windows">Descendants of the launcher with a visible main window.</param>
/// <param name="NotInspectable">Descendants with a window that could not be identified at all.</param>
/// <param name="Elevated">Descendants with a window that run as administrator, identified from
/// the system's process list (the app cannot open them; they go through the scheduled task).</param>
public sealed record LaunchedWindows(IReadOnlyList<WindowedProcess> Windows, int NotInspectable, IReadOnlyList<WindowedProcess> Elevated)
{
    public static LaunchedWindows None { get; } = new([], 0, []);
}

/// <summary>How a polite "close your window" request went.</summary>
public enum WindowCloseResult
{
    /// <summary>The request reached the window; the game decides what to do with it.</summary>
    Sent,

    /// <summary>The window or the process is already gone (or the PID now belongs to
    /// something else).</summary>
    Gone,

    /// <summary>Windows refused to deliver it: a window of a program running as
    /// administrator does not take messages from a program that is not.</summary>
    Denied,
}

/// <summary>
/// The window-level operations the close-game action needs, kept behind an interface so
/// every rule that decides <em>what</em> to close is tested without Windows. Process-level
/// operations (waiting, ending a tree, finding the launcher) come from
/// <see cref="IProcessController"/>, shared with the launcher module (ADR 0008).
/// </summary>
/// <remarks>Like <see cref="IProcessController"/>, every method that acts on a process
/// first confirms that the <see cref="ProcessIdentity"/> still names the same process (same
/// PID and start time) and does nothing otherwise.</remarks>
public interface IGameWindowController
{
    /// <summary>The window in the foreground right now and its process.</summary>
    ForegroundWindow GetForeground();

    /// <summary>Asks <paramref name="window"/> to close, like clicking its X
    /// (<c>WM_CLOSE</c>).</summary>
    WindowCloseResult RequestCloseWindow(ProcessIdentity process, nint window);

    /// <summary>Posts a harmless message that only this app knows to <paramref name="window"/> to
    /// learn whether this app can reach it: <see cref="WindowCloseResult.Denied"/> means the window
    /// belongs to a program that runs as administrator. Never changes anything in the window.</summary>
    WindowCloseResult ProbeWindow(ProcessIdentity process, nint window);

    /// <summary>Whether <paramref name="process"/> still has a window the person can see, minimized or not. Also answers for
    /// programs that run as administrator.</summary>
    bool HasShownWindow(ProcessIdentity process);

    /// <summary>Every process started by <paramref name="process"/>, children and their
    /// children. Processes that cannot be inspected are left out.</summary>
    IReadOnlyList<ProcessIdentity> GetDescendants(ProcessIdentity process);

    /// <summary>Every process started by <paramref name="process"/> (children and their
    /// children) that shows a visible main window, with that window.</summary>
    LaunchedWindows GetWindowedDescendants(ProcessIdentity process);

    /// <summary>Ends <paramref name="process"/> alone, leaving its children. True when it is
    /// gone afterwards (or was already gone).</summary>
    Task<bool> KillProcessAsync(ProcessIdentity process, CancellationToken cancellationToken);

    /// <summary>Tries to put the main window of <paramref name="process"/> in the foreground.
    /// Windows may refuse a background program this; false then.</summary>
    bool BringToFront(ProcessIdentity process);

    /// <summary>One line for the log about how the main window of <paramref name="process"/> sits
    /// on the screen: its size and position, the monitor's, whether it covers the monitor, whether
    /// it is in front, and the taskbar. For finding out why the taskbar stays over a full-screen
    /// launcher after the resolution changed during a stream. Null when the window cannot be
    /// read. Changes nothing.</summary>
    string? DescribeWindowLayout(ProcessIdentity process);

    /// <summary>Makes the window of a full-screen <paramref name="process"/> cover its monitor
    /// exactly when it is full-screen sized but shifted. After the resolution changes while the
    /// launcher is in the background, Windows can leave its window as a maximized one (starting
    /// at -8,-8, so its bottom edge falls short of the screen); Windows then does not treat it as
    /// full screen and the taskbar stays over it. A window smaller than its monitor (a normal
    /// maximized window that stops at the taskbar) is left alone.</summary>
    LauncherFit FitToMonitor(ProcessIdentity process);
}

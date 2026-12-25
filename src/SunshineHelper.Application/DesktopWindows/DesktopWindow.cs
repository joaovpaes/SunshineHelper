using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.DesktopWindows;

/// <summary>One window of the overlay's Windows screen (docs/adr/0021-tela-janelas-do-overlay.md).</summary>
/// <param name="Handle">The window.</param>
/// <param name="Title">Its title, for the screen only: it never goes to the log.</param>
/// <param name="Process">The process that owns it, by PID and start time; null when it could not
/// be identified at all.</param>
/// <param name="Elevated">True when the process runs as administrator (the app reaches it only
/// through the scheduled task, docs/adr/0017-fechar-jogo-de-administrador.md).</param>
/// <param name="Minimized">True when the window is minimized.</param>
public sealed record DesktopWindow(nint Handle, string Title, ProcessIdentity? Process, bool Elevated, bool Minimized)
{
    /// <summary>Whether the program's file is in the Windows folder; null when its path could not be read.</summary>
    public bool? InWindowsFolder { get; init; }
}

/// <summary>Lists the windows the way Alt+Tab would, kept behind an interface so every rule of
/// the Windows screen is tested without Windows.</summary>
public interface IDesktopWindowList
{
    /// <summary>The program windows on the desktop, the one in front first: visible, with a
    /// title, without an owner, not a tool window and not hidden by the desktop window manager.
    /// The windows of this app (the overlay among them) are left out.</summary>
    IReadOnlyList<DesktopWindow> List();
}

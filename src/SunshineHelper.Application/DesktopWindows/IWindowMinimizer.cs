namespace SunshineHelper.Application.DesktopWindows;

/// <summary>Gets a window out of the way without closing it.</summary>
public interface IWindowMinimizer
{
    /// <summary>Asks the window to minimize and waits a moment for it. True when it no longer covers anything: minimized, hidden
    /// or gone; false when Windows refused (a program that runs as administrator) or it did not obey in time (a frozen
    /// one).</summary>
    Task<bool> MinimizeAsync(nint window, CancellationToken cancellationToken);
}

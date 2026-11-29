namespace SunshineHelper.Application.CloseGame;

/// <summary>What happened when the launcher window was checked against its monitor after the
/// app brought it back (<see cref="IGameWindowController.FitToMonitor"/>).</summary>
public enum LauncherFit
{
    /// <summary>No visible, not minimized window to look at.</summary>
    NoWindow,

    /// <summary>The window already covers its monitor; nothing was changed.</summary>
    AlreadyCovers,

    /// <summary>The window is not full-screen sized (for example a maximized desktop window that
    /// stops at the taskbar); left as it is on purpose.</summary>
    NotFullScreen,

    /// <summary>The window was full-screen sized but shifted (the "-8,-8" of a maximized window),
    /// so it did not cover the monitor and the taskbar stayed over it; it was moved to cover the
    /// monitor exactly.</summary>
    Fitted,

    /// <summary>The window needed moving but Windows refused or it still does not cover the
    /// monitor afterwards.</summary>
    Failed,
}

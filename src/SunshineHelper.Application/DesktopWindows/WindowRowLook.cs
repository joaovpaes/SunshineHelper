using SunshineHelper.Application.Launcher;

namespace SunshineHelper.Application.DesktopWindows;

/// <summary>What a line of the Windows screen is, which picks its icon.</summary>
public enum WindowKind
{
    Program,
    Game,
    Launcher,
    Administrator,
}

/// <summary>The icon of a line of the Windows screen and whether it is the game this app froze
/// (E19f). The only program known to be a game is the frozen one. Pure.</summary>
public sealed record WindowRowLook(WindowKind Kind, bool Frozen)
{
    /// <param name="pausedGame">The game this app froze, or null.</param>
    public static WindowRowLook Of(DesktopWindow window, WindowTags tags, ProcessIdentity? pausedGame)
    {
        ArgumentNullException.ThrowIfNull(window);

        bool frozen = pausedGame is not null
            && window.Process is { } process
            && process.Id == pausedGame.Id
            && string.Equals(process.Name, pausedGame.Name, StringComparison.OrdinalIgnoreCase);

        WindowKind kind = (tags & WindowTags.Elevated) != 0 ? WindowKind.Administrator
            : (tags & WindowTags.Launcher) != 0 ? WindowKind.Launcher
            : frozen ? WindowKind.Game
            : WindowKind.Program;
        return new WindowRowLook(kind, frozen);
    }
}

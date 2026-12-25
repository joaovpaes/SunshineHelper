using SunshineHelper.Application.Channel;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Transitions;

namespace SunshineHelper.Application.DesktopMode;

/// <summary>What <see cref="DesktopModeService"/> works with.</summary>
public sealed record DesktopModeParts
{
    public required LiveSessionOwner Live { get; init; }

    public required GamePauseService Pause { get; init; }

    public required IDesktopWindowList List { get; init; }

    public required IWindowMinimizer Minimizer { get; init; }

    /// <summary>The window in front, and the size of Playnite's when it is back.</summary>
    public required IGameWindowController Windows { get; init; }

    /// <summary>Brings Playnite back to the front.</summary>
    public required ICurtainWindows Focus { get; init; }

    /// <summary>The game Playnite points at.</summary>
    public required PauseTargetResolver Targets { get; init; }

    public required IProcessController Processes { get; init; }

    /// <summary>What the session hid of Windows: the taskbar, the black backdrop and the mouse pointer.</summary>
    public required IReadOnlyList<ISessionCover> Covers { get; init; }

    /// <summary>Runs work with no start or end of a stream next to it (<see cref="TriggerChannelHandler.RunInTurnAsync"/>).</summary>
    public required Func<Func<CancellationToken, Task>, CancellationToken, Task> Turn { get; init; }

    public required IDesktopModeCard Card { get; init; }

    /// <summary>Playnite is in front again: it must listen to the controller (D-PLAYNITE-PRESO-EM-EXECUCAO).</summary>
    public required Action PlayniteReturned { get; init; }

    public required ICurrentSettingsProvider Settings { get; init; }

    public required TimeProvider Time { get; init; }

    public required IDiagnosticLog Log { get; init; }
}

/// <summary>The card that stays on the screen in the desktop mode, with the way back. Both may be called from any thread, and
/// again with nothing to change.</summary>
public interface IDesktopModeCard
{
    void Show();

    void Hide();
}

/// <summary>How the request to open the desktop mode ended.</summary>
public enum DesktopModeResult
{
    Opened,

    /// <summary>There is no stream, or it ended meanwhile.</summary>
    NoStream,

    /// <summary>The game did not get out of the way: it runs as administrator or does not answer.</summary>
    GameStays,
}

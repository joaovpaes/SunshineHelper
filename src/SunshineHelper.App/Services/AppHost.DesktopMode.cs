using System.Windows.Threading;
using SunshineHelper.Application.DesktopMode;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Infrastructure.DesktopWindows;
using SunshineHelper.Infrastructure.Launcher;
using SunshineHelper.Infrastructure.Transitions;

namespace SunshineHelper.App.Services;

/// <summary>The desktop mode (CE5, docs/adr/0070-modo-desktop-para-corrigir-erros.md): what it is made of and what the overlay asks
/// of it.</summary>
internal sealed partial class AppHost
{
    private DesktopModeService? _desktopMode;

    /// <summary>What the session hides of Windows.</summary>
    internal IReadOnlyList<ISessionCover> SessionCovers { get; init; } = [];

    /// <summary>Makes the mode, with its card. Called once, on the UI thread; without it the mode never opens.</summary>
    internal DesktopModeCardHost StartDesktopMode(Dispatcher dispatcher)
    {
        var card = new DesktopModeCardHost(dispatcher, _diagnosticLog, new WindowsTaskManager(_diagnosticLog));
        var mode = new DesktopModeService(new DesktopModeParts
        {
            Live = Live,
            Pause = Pause,
            List = new WindowsDesktopWindowList(),
            Minimizer = new WindowsWindowMinimizer(),
            Windows = _gameWindows,
            Focus = new WindowsCurtainWindows(),
            Targets = GameTargets,
            Processes = new WindowsProcessController(),
            Covers = SessionCovers,
            Turn = _handler.RunInTurnAsync,
            Card = card,
            PlayniteReturned = () => PlayniteQuiet?.LauncherReturned(),
            Settings = Settings,
            Time = TimeProvider.System,
            Log = _diagnosticLog,
        });
        card.GoBack = () => mode.ReturnToPlayniteAsync(CancellationToken.None);
        _desktopMode = mode;
        return card;
    }

    public Task<DesktopModeResult> OpenDesktopModeAsync(CancellationToken cancellationToken) => _desktopMode is { } mode
        ? Task.Run(() => mode.EnterAsync(cancellationToken), cancellationToken)
        : Task.FromResult(DesktopModeResult.NoStream);

    public Task LeaveDesktopModeAsync(string why, CancellationToken cancellationToken) => _desktopMode is { } mode
        ? Task.Run(() => mode.LeaveAsync(why, cancellationToken), cancellationToken)
        : Task.CompletedTask;
}

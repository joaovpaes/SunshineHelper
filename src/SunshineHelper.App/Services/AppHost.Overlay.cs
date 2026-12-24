using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;
using SunshineHelper.Infrastructure.CloseGame;
using SunshineHelper.Infrastructure.DesktopWindows;
using SunshineHelper.Infrastructure.Diagnostics;
using SunshineHelper.Infrastructure.Fps;
using SunshineHelper.Infrastructure.Launcher;
using SunshineHelper.Infrastructure.Playnite;
using SunshineHelper.Protocol;

namespace SunshineHelper.App.Services;

/// <summary>What the overlay asks of the app (<see cref="IOverlayServices"/>).</summary>
internal sealed partial class AppHost
{
    private int _streamEndCount;
    private WindowActionService? _windowActions;
    private OverlayFrontService? _overlayFront;
    private PlayniteOverlayQuiet? _playniteQuiet;
    private ProblemMarker? _problemMarker;

    /// <summary>Raised (on a background thread) when the user holds the overlay combo during a
    /// stream. The window opens on the UI thread, in <see cref="OverlayHost"/>.</summary>
    public event Action? OverlayRequested;

    /// <summary>The same request, from the "Open overlay" button of the Dashboard.</summary>
    public void RequestOverlay() => OverlayRequested?.Invoke();

    /// <summary>The window in front and its process, the way closing the game sees it; the overlay
    /// reads it before it opens, to know which game to pause.</summary>
    public ForegroundWindow GetGameForeground() => _gameWindows.GetForeground();

    /// <summary>The overlay's Windows screen: the list of windows and what X and Y do
    /// (docs/adr/0021-tela-janelas-do-overlay.md). Created on first use; UI thread only.</summary>
    public WindowActionService WindowActions => _windowActions ??= new WindowActionService(
        new WindowsDesktopWindowList(),
        _gameWindows,
        new WindowsProcessController(),
        Settings,
        Status,
        new WindowsElevatedGameCloser(),
        _diagnosticLog);

    /// <summary>Brings the overlay to the front through the administrator task when a game that runs
    /// as administrator keeps the app from doing it (docs/adr/0017-fechar-jogo-de-administrador.md,
    /// section 7). Created on first use; UI thread only.</summary>
    public OverlayFrontService OverlayFront => _overlayFront ??= new OverlayFrontService(
        new WindowsElevatedGameCloser(),
        OwnProcess.Identity,
        _diagnosticLog,
        _gameWindows.ProbeWindow);

    /// <summary>Keeps the overlay's buttons away from Playnite (D-OVERLAY-PLAYNITE-ENTRADA). Created on first use.</summary>
    public PlayniteOverlayQuiet? PlayniteQuiet => _playniteQuiet ??= new PlayniteOverlayQuiet(
        new WindowsPlayniteWindowFinder(),
        _gameWindows.GetForeground,
        new WindowsPlayniteActivation(),
        Settings,
        _diagnosticLog);

    /// <inheritdoc/>
    public bool PlayniteMuted => PlayniteMuteNote?.Exists() == true;

    public Task<OverlayGame?> CurrentGameAsync() => NowPlaying?.ReadAsync() ?? Task.FromResult<OverlayGame?>(null);

    public Task<RtssWarning> ReadRtssAsync() => Task.Run(() => RtssStartTask.IsRunning() ? RtssWarning.None
        : RtssStartTask.CanStart() ? RtssWarning.CanOpen : RtssWarning.CannotOpen);

    public Task<bool> OpenRtssAsync() => Task.Run(RtssStartTask.Start);

    public Task<bool?> ReadRtssOsdAsync() => Task.Run(_rtssOsd.Read);

    public Task<bool?> SetRtssOsdAsync(bool visible) => Task.Run(() => _rtssOsd.Change(visible));

    public bool? CursorHidden => _sessionCursor.State;

    public Task<bool?> SetCursorHiddenAsync(bool hidden) => Task.Run(() => _sessionCursor.Change(hidden));

    public IReadOnlyList<UserNotice> TakeStartNotices() => _handler.TakeStartNotices();

    public Task<bool> CanEndSessionAsync() =>
        EndSession is { } service ? Task.Run(service.Available) : Task.FromResult(false);

    public Task<EndSessionOutcome> EndSessionAsync(CancellationToken cancellationToken) =>
        EndSession is { } service
            ? Task.Run(() => service.EndAsync(cancellationToken), cancellationToken)
            : Task.FromResult(new EndSessionOutcome(EndSessionResult.NoGate));

    /// <summary>"Restore now" from the overlay: puts the screen back like a plain disconnect
    /// with "revert on disconnect" on. The launcher stays open, because the stream goes on and
    /// the game was started from it (docs/adr/0008-modulo-launcher.md).</summary>
    public Task<ChannelResponse> RestoreNowAsync(CancellationToken cancellationToken) =>
        _handler.HandleAsync(new TriggerRequest { Op = TriggerOp.SessionEnd, Reason = SessionEndReason.Disconnect }, cancellationToken);

    /// <summary>Profiles and Adjust from the overlay: puts <paramref name="active"/> in place in the
    /// session <paramref name="sessionId"/>, through the same queue as the start and the end of a
    /// session (docs/adr/0018-trocar-perfil-no-meio-da-sessao.md).</summary>
    public Task<SessionChangeResult> ChangeEnvironmentAsync(string sessionId, ActiveEnvironment active, CancellationToken cancellationToken) =>
        _handler.ChangeEnvironmentIfCurrentAsync(sessionId, active, cancellationToken);

    /// <inheritdoc/>
    public int StreamEndCount => Volatile.Read(ref _streamEndCount);

    private void CountStreamEnd() => Interlocked.Increment(ref _streamEndCount);

    /// <summary>"Mark problem" (T3): log of the last two minutes, picture of the main monitor and the
    /// current game, kept in <c>diagnosticos\problemas</c>. Off the UI thread; never throws.</summary>
    public ProblemMark MarkProblem(ProblemOrigin origin)
    {
        _problemMarker ??= new ProblemMarker(
            new FileProblemStore(FileProblemStore.DefaultFolder, FileDiagnosticLog.DefaultPath, WindowsScreenCapture.CapturePrimaryAsPng),
            _playniteGame,
            TimeProvider.System,
            _diagnosticLog);
        return _problemMarker.Mark(origin);
    }

    /// <summary>Whether the "Mark problem" switch is on (tray item).</summary>
    public bool MarkProblemEnabled => new FeatureFlags(Settings).IsEnabled(FeatureCatalog.MarkProblemKey);

    /// <summary>Stops every combo from firing until the returned handle is disposed (the overlay
    /// does this while it records a combo; docs/adr/0020-combos-por-perfil-e-gravacao-pelo-overlay.md).
    /// Without a watcher there is nothing to stop.</summary>
    public IDisposable SuspendCombos() => _watcher?.SuspendCombos() ?? NullDisposable.Instance;

    private sealed class NullDisposable : IDisposable
    {
        public static readonly NullDisposable Instance = new();

        public void Dispose()
        {
        }
    }
}

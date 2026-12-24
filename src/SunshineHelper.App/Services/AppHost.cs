using System.IO;
using System.Reflection;
using SunshineHelper.Application.Audio;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Devices;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Monitoring;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Settings;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Monitoring;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Infrastructure.Audio;
using SunshineHelper.Infrastructure.Channel;
using SunshineHelper.Infrastructure.CloseGame;
using SunshineHelper.Infrastructure.Controller;
using SunshineHelper.Infrastructure.DesktopWindows;
using SunshineHelper.Infrastructure.Diagnostics;
using SunshineHelper.Infrastructure.Display;
using SunshineHelper.Infrastructure.Fps;
using SunshineHelper.Infrastructure.Launcher;
using SunshineHelper.Infrastructure.Monitoring;
using SunshineHelper.Infrastructure.Overlay;
using SunshineHelper.Infrastructure.Pause;
using SunshineHelper.Infrastructure.Playnite;
using SunshineHelper.Infrastructure.Session;
using SunshineHelper.Infrastructure.Settings;
using SunshineHelper.Infrastructure.Transitions;
using SunshineHelper.Protocol;

namespace SunshineHelper.App.Services;

/// <summary>
/// The composition root: builds the real modules, orchestrator, pipe channel and log
/// monitor and keeps them running for the life of the app (docs/adr/0006-hospedagem-do-app.md).
/// Order matters at startup: settings first, then recovery of a session a previous run
/// left behind, and only then the pipe — so a client connecting during recovery never
/// races with it.
/// </summary>
internal sealed class AppHost : IAsyncDisposable, ICrashRecoveryTarget, IOverlayServices
{
    private readonly CancellationTokenSource _stopping = new();
    private readonly TriggerChannelHandler _handler;
    private int _streamEndCount;
    private readonly NamedPipeChannelServer _pipeServer;
    private readonly SettingsService _settingsService;
    private readonly ISessionSnapshotStore _store;
    private ControllerWatcher? _watcher;
    private WindowActionService? _windowActions;
    private OverlayFrontService? _overlayFront;
    private PlayniteOverlayQuiet? _playniteQuiet;
    private ProblemMarker? _problemMarker;
    private readonly IDiagnosticLog _diagnosticLog;
    private readonly IPlayniteGameReader _playniteGame;
    private readonly SemaphoreSlim _updateGate = new(1, 1);
    private readonly IGameWindowController _gameWindows;
    private CancellationTokenSource? _monitorStopping;
    private Task? _monitorTask;
    private Task? _watchdogTask;
    private Task? _silentLaunchersTask;
    private Task? _triggerWatchTask;
    private Task? _gamepadCheckTask;
    private Task? _controllerTask;
    private PlayniteAudioSessionWatcher? _audioWatcher;
    private IDisposable? _rescueWatch;

    private AppHost(
        CurrentSettingsHolder settings,
        SessionStatusReader status,
        IReadOnlyList<string> startupProblems,
        TriggerChannelHandler handler,
        NamedPipeChannelServer pipeServer,
        SettingsService settingsService,
        ISessionSnapshotStore store,
        IDiagnosticLog diagnosticLog,
        DeviceRegistry devices,
        GamePauseService pause,
        IGameWindowController gameWindows,
        GameNameResolver gameNames,
        PauseTargetResolver gameTargets,
        LiveSessionOwner live,
        IPlayniteGameReader playniteGame)
    {
        Settings = settings;
        Status = status;
        StartupProblems = startupProblems;
        _handler = handler;
        handler.StreamQuitAnswered += CountStreamEnd;
        _pipeServer = pipeServer;
        _settingsService = settingsService;
        _store = store;
        _diagnosticLog = diagnosticLog;
        Live = live;
        _playniteGame = playniteGame;
        Devices = devices;
        Pause = pause;
        _gameWindows = gameWindows;
        MissingTrigger = new MissingTriggerWatch(new TriggerFiles(), settings, TimeProvider.System, diagnosticLog);
        VirtualGamepad = new VirtualGamepadCheck(new TriggerFiles(), new WindowsSystemFactsReader(), settings, TimeProvider.System, diagnosticLog);
        GameNames = gameNames;
        GameTargets = gameTargets;
    }

    public CurrentSettingsHolder Settings { get; }

    /// <summary>The name Playnite shows for a game, from the extension's file, for alerts and
    /// questions (docs/adr/0022-nome-do-jogo-pela-extensao-do-playnite.md). Display only.</summary>
    public GameNameResolver GameNames { get; }

    /// <summary>Finds the game Playnite points at, for "Close the game" in the overlay (E19c-2).</summary>
    public PauseTargetResolver GameTargets { get; }

    /// <summary>What the app knows of the stream in progress and what it shows over it: the curtain, the overlay and the
    /// notices tell it and ask it, never one another (docs/adr/0069-um-so-dono-do-estado-da-sessao.md).</summary>
    public LiveSessionOwner Live { get; }

    /// <summary>The devices that have connected, for the Devices screen.</summary>
    public DeviceRegistry Devices { get; }

    public SessionStatusReader Status { get; }

    /// <summary>Whether the Trigger Sunshine runs is still there
    /// (docs/adr/0061-auxiliar-elevado-separado-do-trigger.md, section 3).</summary>
    public MissingTriggerWatch MissingTrigger { get; }

    /// <summary>Whether Sunshine creates the controller the overlay reads (ADR 0042, CT1).</summary>
    public VirtualGamepadCheck VirtualGamepad { get; }

    /// <summary>Pauses the game while the overlay is open and makes sure it runs again
    /// (docs/adr/0019-pausar-o-jogo-e-combos-menos-intrusivos.md).</summary>
    public GamePauseService Pause { get; }

    /// <summary>The note that proves this app muted Playnite (ADR 0063); the overlay reads it for its chip.</summary>
    public IPlayniteMuteNote? PlayniteMuteNote { get; init; }

    /// <inheritdoc/>
    public bool PlayniteMuted => PlayniteMuteNote?.Exists() == true;

    /// <summary>The open game for the card of the overlay's home screen (E27a).</summary>
    public NowPlayingReader? NowPlaying { get; init; }

    public Task<OverlayGame?> CurrentGameAsync() => NowPlaying?.ReadAsync() ?? Task.FromResult<OverlayGame?>(null);

    public Task<RtssWarning> ReadRtssAsync() => Task.Run(() => RtssStartTask.IsRunning() ? RtssWarning.None
        : RtssStartTask.CanStart() ? RtssWarning.CanOpen : RtssWarning.CannotOpen);

    public Task<bool> OpenRtssAsync() => Task.Run(RtssStartTask.Start);

    /// <summary>RTSS's statistics, for the overlay's row and the session's snapshot (I32).</summary>
    private static readonly RtssOsd _rtssOsd = new();

    public Task<bool?> ReadRtssOsdAsync() => Task.Run(_rtssOsd.Read);

    public Task<bool?> SetRtssOsdAsync(bool visible) => Task.Run(() => _rtssOsd.Change(visible));

    /// <summary>The mouse pointer, for the overlay's "Mouse" row and the session's snapshot (I41).</summary>
    private static readonly SessionCursor _sessionCursor = new(new WindowsSystemCursor());

    public bool? CursorHidden => _sessionCursor.State;

    /// <summary>"End session" of the overlay (I43a, ADR 0068); null in the offline host.</summary>
    internal EndSessionService? EndSession { get; init; }

    public IReadOnlyList<UserNotice> TakeStartNotices() => _handler.TakeStartNotices();

    public Task<bool> CanEndSessionAsync() =>
        EndSession is { } service ? Task.Run(service.Available) : Task.FromResult(false);

    public Task<EndSessionOutcome> EndSessionAsync(CancellationToken cancellationToken) =>
        EndSession is { } service
            ? Task.Run(() => service.EndAsync(cancellationToken), cancellationToken)
            : Task.FromResult(new EndSessionOutcome(EndSessionResult.NoGate));

    public Task<bool?> SetCursorHiddenAsync(bool hidden) => Task.Run(() => _sessionCursor.Change(hidden));

    /// <summary>The user's own pictures for the profiles' cards: not a cache, never deleted by the app's limits.</summary>
    private static string CardFolder(string settingsFile) =>
        Path.Combine(Path.GetDirectoryName(settingsFile) ?? string.Empty, "cartoes");

    /// <summary>The profile's own picture, when its card uses one and the file is still there.</summary>
    internal string? CardImage(ProfileCurtainSettings curtain) => curtain is { Kind: CurtainCardKind.Image, ImageFile: { } file }
        ? new CurtainCoverStore(CoverFolder(SettingsFile), _diagnosticLog, cards: CardFolder(SettingsFile)).CardImage(file)
        : null;

    /// <summary>Copies the picture chosen for a card into the app's folder and returns the copy's name; null when it
    /// cannot be used.</summary>
    internal string? ImportCardImage(string path) =>
        new CurtainCoverStore(CoverFolder(SettingsFile), _diagnosticLog, cards: CardFolder(SettingsFile)).ImportCard(path);

    private static string CoverFolder(string settingsFile) =>
        Path.Combine(Path.GetDirectoryName(settingsFile) ?? string.Empty, "cache", "capas");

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

    /// <summary>What the on-screen alert of the close-game combo should show (held, cancelled,
    /// result). Fed from the controller thread; <see cref="CloseGameAlertHost"/> draws it.</summary>
    public CloseGameAlertModel CloseGameAlert { get; } = new();

    /// <summary>The close-game service, set when the controller watcher starts. The overlay's
    /// "close window" shortcut uses it for games that run as administrator.</summary>
    public CloseGameService? CloseGame { get; private set; }

    /// <summary>Raised (on a background thread) when the user holds the overlay combo during a
    /// stream. The window opens on the UI thread, in <see cref="OverlayHost"/>.</summary>
    public event Action? OverlayRequested;

    /// <summary>Raised (on a background thread) when "Restore the PC" in Playnite's menu was answered (E12d); the tray
    /// tells the person.</summary>
    public event Action<PlayniteRescueResult>? PlayniteRescued;

    /// <summary>The channel's events for the curtain (E23c), raised on a background thread.</summary>
    public event Action<string, ClientProfile, DesiredEnvironment>? StreamStarting
    {
        add => _handler.SessionApplying += value;
        remove => _handler.SessionApplying -= value;
    }

    public event Action<bool>? StreamApplied
    {
        add => _handler.SessionApplyFinished += value;
        remove => _handler.SessionApplyFinished -= value;
    }

    public event Action? StreamEnded
    {
        add => _handler.SessionEndAnswered += value;
        remove => _handler.SessionEndAnswered -= value;
    }

    /// <summary>The "waiting for the controller" card's rules (I33), over the real controllers.</summary>
    internal ControllerWaitNotice CreateControllerWaitNotice() =>
        new(GamepadReader, TimeProvider.System, _diagnosticLog);

    /// <summary>The curtain service over the real windows and processes; <paramref name="notices"/> is Playnite's
    /// notice file, for the caller to watch.</summary>
    internal CurtainService CreateCurtain(ICurtainSurface surface, Action<Action> post, out IPlayniteNoticeSource notices)
    {
        var covers = new CurtainCoverStore(
            CoverFolder(SettingsFile),
            _diagnosticLog,
            cards: CardFolder(SettingsFile));
        notices = new FilePlayniteNoticeSource();
        return new CurtainService(
            surface,
            new WindowsWindowCoverage(),
            new WindowsCurtainWindows(),
            _gameWindows,
            new WindowsProcessController(),
            new WindowsGameProcessSearch(),
            GameTargets,
            Settings,
            notices,
            covers,
            TimeProvider.System,
            _diagnosticLog,
            new WindowsGameWindowWatch(post),
            _playniteGame,
            new LauncherIdentifier(new WindowsLauncherPrograms()),
            Live,
            new WindowsEndSessionPlaynite().GateRunning,
            _sessionCursor);
    }

    /// <summary>The same request, from the "Open overlay" button of the Dashboard.</summary>
    public void RequestOverlay() => OverlayRequested?.Invoke();

    /// <summary>Writes a line to the app log, for the parts of the UI that have something to
    /// say about a stream (the overlay's focus, for one).</summary>
    /// <summary>Starts work no one waits for (a button handler) and logs a failure (M13c).</summary>
    /// <summary>Pays, when a stream starts, the first use of the Task Scheduler that the first pause of an
    /// administrator game would otherwise pay (D-OVERLAY-PRIMEIRA-ABERTURA).</summary>
    private static void WarmUpElevatedTask(IDiagnosticLog log)
    {
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        WindowsElevatedGameCloser.WarmUp();
        int ms = (int)System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        log.Write(
            DiagnosticLevel.Info,
            "overlay",
            DiagnosticEvents.OverlayWarmUp,
            string.Create(System.Globalization.CultureInfo.InvariantCulture, $"administrator task read ahead of the first pause in {ms} ms"));
    }

    internal void Fire(Task task, string area, string what) => task.Observe(_diagnosticLog, area, what);

    public void Log(DiagnosticLevel level, string source, string message) =>
        _diagnosticLog.Write(level, source, message);

    public void Log(DiagnosticLevel level, string source, DiagnosticEvent logEvent, string message) =>
        _diagnosticLog.Write(level, source, logEvent, message);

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

    /// <inheritdoc/>
    public int StreamEndCount => Volatile.Read(ref _streamEndCount);

    private void CountStreamEnd() => Interlocked.Increment(ref _streamEndCount);

    /// <summary>"Restore now" from the overlay: puts the screen back like a plain disconnect
    /// with "revert on disconnect" on. The launcher stays open, because the stream goes on and
    /// the game was started from it (docs/adr/0008-modulo-launcher.md).</summary>
    public Task<ChannelResponse> RestoreNowAsync(CancellationToken cancellationToken) =>
        _handler.HandleAsync(new TriggerRequest { Op = TriggerOp.SessionEnd, Reason = SessionEndReason.Disconnect }, cancellationToken);

    /// <inheritdoc/>
    public Task ResumePausedGameAsync(CancellationToken cancellationToken) =>
        Pause.ResumeAsync("the app is going down", cancellationToken);

    /// <inheritdoc/>
    /// <remarks>Like "Restore now": the screen goes back and the launcher stays, because the
    /// stream may go on without the app. Waits up to the barrier ceiling; the crash guard's own
    /// budget is shorter and decides.</remarks>
    public Task RestoreSessionAsync(CancellationToken cancellationToken) =>
        _handler.HandleAsync(
            new TriggerRequest
            {
                Op = TriggerOp.SessionEnd,
                Reason = SessionEndReason.Disconnect,
                WaitMs = Settings.Current.Timing.BarrierCeilingMs,
            },
            cancellationToken);

    /// <summary>Profiles and Adjust from the overlay: puts <paramref name="active"/> in place in the
    /// session <paramref name="sessionId"/>, through the same queue as the start and the end of a
    /// session (docs/adr/0018-trocar-perfil-no-meio-da-sessao.md).</summary>
    public Task<SessionChangeResult> ChangeEnvironmentAsync(string sessionId, ActiveEnvironment active, CancellationToken cancellationToken) =>
        _handler.ChangeEnvironmentIfCurrentAsync(sessionId, active, cancellationToken);

    /// <summary>The controller reader, shared by the watcher and the Controller screen.</summary>
    public IGamepadReader GamepadReader { get; internal set; } = new XInputGamepadReader();

    /// <summary>The snapshot store, for the <c>--ui-test</c> scenario that stands a stream up.</summary>
    internal ISessionSnapshotStore SnapshotStore => _store;

    /// <summary>Sends the keys of the overlay's shortcuts (docs/adr/0015-overlay-pelo-controle.md, PR H).</summary>
    public IKeyboardSender KeyboardSender { get; } = new WindowsKeyboardSender();

    /// <summary>Why settings.json was ignored in favour of defaults, or why a leftover
    /// session could not be put back. Empty when everything went well.</summary>
    public IReadOnlyList<string> StartupProblems { get; }

    /// <summary>What is wrong with settings.json, in words for the panel.</summary>
    public IReadOnlyList<UserNotice> SettingsNotices { get; private init; } = [];

    /// <summary>What the restore at startup could not do, in words for the panel.</summary>
    public IReadOnlyList<UserNotice> RestoreNotices { get; private init; } = [];

    /// <summary>False until the user sets the Sunshine log path; the log reader (resume
    /// and plain disconnect) is off until then, the pipe works regardless.</summary>
    public bool LogMonitorRunning => _monitorTask is not null;

    /// <summary>What the Sunshine log level looks like, judged when the log reader starts.
    /// <see cref="LogLevelVerdict.Insufficient"/> means /cancel and /resume would never
    /// show up; the app only says so, it never edits Sunshine's configuration.</summary>
    public LogLevelVerdict LogLevel { get; private set; } = LogLevelVerdict.Unknown;

    /// <summary>Three numbers on purpose: the fourth one made "1.0.0.0" look like an IP
    /// address to the redactor.</summary>
    public static string AppVersion { get; } = ReadVersion();

    /// <summary>The informational version keeps the "-preview.2" suffix that the numeric
    /// assembly version drops; the "+commit" build metadata the SDK appends is cut off.</summary>
    private static string ReadVersion()
    {
        var assembly = typeof(AppHost).Assembly;
        string? informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
        {
            int plus = informational.IndexOf('+', StringComparison.Ordinal);
            return plus >= 0 ? informational[..plus] : informational;
        }

        return assembly.GetName().Version?.ToString(3) ?? "unknown";
    }

    public static string SettingsPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SunshineHelper",
        "settings.json");

    /// <summary>Where the record of a paused game lives (next to the session snapshot).</summary>
    public static string PausedGamePath { get; } = Path.Combine(
        Path.GetDirectoryName(FileSessionSnapshotStore.DefaultPath()) ?? string.Empty,
        "paused.json");

    public static string DevicesPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SunshineHelper",
        "devices.json");

    /// <summary>The settings file this host reads and saves: the user's own, or a test folder's.</summary>
    public string SettingsFile { get; private init; } = SettingsPath;

    /// <summary>The host of the UI tests (E37a, ADR 0048): fake settings given by the test, every file under
    /// <paramref name="folder"/>, and nothing that listens or watches (no pipe, no log reader, no controller, no
    /// audio), no modules (nothing is applied to the PC) and no recovery of a session left behind. The user's own
    /// settings.json, snapshot and devices list are never read or written.</summary>
    internal static Task<AppHost> StartOfflineAsync(AppSettings settings, string folder, IDiagnosticLog? diagnosticLog = null) =>
        BuildAsync(
            diagnosticLog ?? new NullDiagnosticLog(),
            uiTestGamepad: null,
            new AppPaths(
                Path.Combine(folder, "settings.json"),
                Path.Combine(folder, "session.json"),
                Path.Combine(folder, "paused.json"),
                Path.Combine(folder, "devices.json")),
            settings,
            CancellationToken.None);

    /// <param name="diagnosticLog">The app log, created by the app before anything else so the
    /// crash guard can write to it even when this start fails.</param>
    /// <param name="backdrop">The black session backdrop's window (E25b); without it the session has no backdrop.</param>
    public static Task<AppHost> StartAsync(IDiagnosticLog diagnosticLog, CancellationToken cancellationToken, IGamepadReader? uiTestGamepad = null, ISessionBackdrop? backdrop = null) =>
        BuildAsync(
            diagnosticLog,
            uiTestGamepad,
            new AppPaths(SettingsPath, FileSessionSnapshotStore.DefaultPath(), PausedGamePath, DevicesPath),
            offlineSettings: null,
            cancellationToken,
            backdrop);

    /// <param name="offlineSettings">Set only by <see cref="StartOfflineAsync"/>: the settings to use instead of the
    /// file, and the sign for "offline".</param>
    private static async Task<AppHost> BuildAsync(IDiagnosticLog diagnosticLog, IGamepadReader? uiTestGamepad, AppPaths paths, AppSettings? offlineSettings, CancellationToken cancellationToken, ISessionBackdrop? backdrop = null)
    {
        bool offline = offlineSettings is not null;
        List<string> problems = [];
        List<UserNotice> settingsNotices = [];

        // A broken or unreadable settings.json must not stop the app: it runs with no
        // profiles (so nothing is applied) and says why.
        var loadedSettings = offlineSettings ?? AppSettings.CreateDefault();
        var settingsService = new SettingsService(new FileSettingsFileStore());
        try
        {
            var loaded = offline
                ? null
                : await settingsService.LoadAsync(paths.Settings, cancellationToken).ConfigureAwait(false);
            if (loaded is null)
            {
                // Offline: the settings were given, the file is not read.
            }
            else if (loaded.Validation.IsValid)
            {
                loadedSettings = loaded.Settings;
            }
            else
            {
                problems.AddRange(loaded.Validation.Errors);
                settingsNotices.Add(new UserNotice(UserNotice.SettingsInvalid));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            problems.Add($"Não foi possível ler settings.json: {ex.Message}");
            settingsNotices.Add(new UserNotice(UserNotice.SettingsUnreadable));
        }

        var settings = new CurrentSettingsHolder(loadedSettings);

        // M19: the event code in each line follows the "diagnostics.eventIds" switch, read at every write.
        if (diagnosticLog is FileDiagnosticLog fileLog)
        {
            var eventIdFlags = new FeatureFlags(settings);
            fileLog.EventIdsEnabled = () => eventIdFlags.IsEnabled(FeatureCatalog.EventIdsKey);
        }

        diagnosticLog.Write(
            DiagnosticLevel.Info,
            "app",
            DiagnosticEvents.AppStarted,
            string.Create(
                System.Globalization.CultureInfo.InvariantCulture,
                $"started: version {AppVersion}, OS {Environment.OSVersion.Version}, {loadedSettings.Profiles.Count} profile(s), log path set: {!string.IsNullOrWhiteSpace(loadedSettings.SunshineLogPath)}"));
        foreach (string problem in problems)
        {
            diagnosticLog.Write(DiagnosticLevel.Warning, "app", DiagnosticEvents.AppStartupProblem, "startup problem: " + problem);
        }

        var store = new FileSessionSnapshotStore(paths.Snapshot);
        var muteNote = new FilePlayniteMuteNote();

        // One reader of Playnite's game file for the whole app (ADR 0069): everyone gets the same answers.
        var playniteGame = new FilePlayniteGameReader(diagnosticLog);
        var playniteAudio = new PlayniteAudioModule(
            new WindowsPlayniteMixer(),
            playniteGame,
            muteNote,
            new FeatureFlags(settings),
            diagnosticLog);
        // E24: opens the stores' programs for the session and closes, later, the ones it opened.
        var silentLaunchers = new SilentLaunchersModule(
            new WindowsLauncherPrograms(),
            new WindowsProcessController(),
            new FileSessionSnapshotStore(Path.Combine(Path.GetDirectoryName(paths.Paused)!, "launchers-to-close.json")),
            settings,
            new FeatureFlags(settings),
            store.Exists,
            diagnosticLog,
            TimeProvider.System);
        // D-PLAYNITE-CONTROLE-SAIDA: a Playnite left in front without being activated ignores the controller.
        var playniteInput = new PlayniteInputModule(
            playniteGame,
            new WindowsPlayniteWindowFinder(),
            new WindowsGameWindowController().GetForeground,
            new WindowsPlayniteActivation(),
            settings,
            TimeProvider.System,
            diagnosticLog);

        var playniteDesktop = new PlayniteDesktopModule(new WindowsPlayniteDesktop(), diagnosticLog);

        // One count of display changes for HDR and resolution (D-TELA-CONFERENCIA-ANTIGA).
        var displayTurns = new DisplayChangeTurns();
        var orchestrator = new SessionOrchestrator(
            offline
                ? []
                : [
                    new PrimaryDisplayModule(diagnosticLog, displayTurns),
                    new HdrModule(displayTurns),
                    new RtssFpsLimitModule(),
                    new LauncherModule(new WindowsProcessController(), settings),
                    playniteAudio,
                    playniteDesktop,
                    new PlayniteSessionModule(new FilePlayniteSessionRequest()),
                    silentLaunchers,
                    new HideTaskbarModule(new WindowsTaskbar(), new FeatureFlags(settings), diagnosticLog),
                    .. (backdrop is null
                        ? Array.Empty<IEnvironmentModule>()
                        : [new SessionBackdropModule(backdrop, new FeatureFlags(settings), diagnosticLog)]),
                    playniteInput,
                    new RtssOsdModule(_rtssOsd, diagnosticLog),
                    new HideCursorModule(_sessionCursor, new FeatureFlags(settings), diagnosticLog),
                ],
            store,
            new UptimeBootIdentityProvider(),
            diagnosticLog);

        // A session left behind by a crash or a reboot is put back before anything can
        // start a new one. The status reader then shows whatever could not be undone.
        var restore = await orchestrator.RestoreAsync(cancellationToken).ConfigureAwait(false);
        // The panel shows plain-words notices; the technical detail of the settings and of the
        // restore goes to the log and the report only.
        problems.AddRange(restore.Problems);

        // A game left paused by a crash or a forced exit runs again before anything else.
        var gameWindows = new WindowsGameWindowController();
        var status = new SessionStatusReader(store);
        var gameNames = new GameNameResolver(playniteGame, new WindowsGameProcessLookup(), diagnosticLog);
        var gameTargets = new PauseTargetResolver(gameNames, new WindowsGameProcessSearch());
        var pause = new GamePauseService(
            gameWindows,
            new WindowsProcessPauser(),
            new FileSessionSnapshotStore(paths.Paused),
            settings,
            status,
            TimeProvider.System,
            diagnosticLog,
            new WindowsElevatedGameCloser(),
            targets: gameTargets);
        await pause.ResumeAsync("found paused when the app started", cancellationToken).ConfigureAwait(false);

        // Only for the Devices screen; a missing or broken devices.json just starts a new list.
        var devices = new DeviceRegistry(new FileSettingsFileStore(), paths.Devices, TimeProvider.System, diagnosticLog);
        await devices.LoadAsync(cancellationToken).ConfigureAwait(false);

        // One owner for what is known of the stream (ADR 0069): the curtain and whoever closes a game share it.
        var live = new LiveSessionOwner(diagnosticLog);

        // M35: "Quit" in Moonlight asks the game Playnite opened to close.
        var quitCloser = new QuitGameCloser(
            gameTargets,
            gameWindows,
            new WindowsProcessController(),
            new WindowsElevatedGameCloser(),
            settings,
            live,
            TimeProvider.System,
            diagnosticLog);
        var handler = new TriggerChannelHandler(orchestrator, settings, diagnosticLog, devices, quitCloser, offline ? null : silentLaunchers, offline ? null : playniteDesktop, new GatedAppCheck(new TriggerFiles(), settings));
        var pipeServer = new NamedPipeChannelServer(handler, diagnosticLog);

        // T1: the session report, written off the channel's thread so the end of a session never waits for it.
        // PF2: the cost of the session (CPU and memory of this process), sampled only while a stream is on.
        var costSampler = new CostSampler(ReadOwnProcess, diagnosticLog, TimeProvider.System, Environment.ProcessorCount);
        handler.SessionStartApplied += costSampler.Start;
        handler.SessionStartApplied += () => Task.Run(() => WarmUpElevatedTask(diagnosticLog))
            .Observe(diagnosticLog, "overlay", "warm up the administrator task");
        // E25c: only reads Windows' rule and writes it in the log (P8: detecting never changes).
        handler.SessionStartApplied += new GameDoNotDisturbReport(new WindowsGameDoNotDisturbSource(), diagnosticLog).Write;
        handler.SessionEndAnswered += costSampler.Stop;
        handler.SessionEndAnswered += () => Task.Run(() => SessionReportFile.TryWrite(FileDiagnosticLog.DefaultPath))
            .Observe(diagnosticLog, "diagnostics", "write the session report");
        var host = new AppHost(settings, status, problems, handler, pipeServer, settingsService, store, diagnosticLog, devices, pause, gameWindows, gameNames, gameTargets, live, playniteGame)
        {
            SettingsFile = paths.Settings,
            SettingsNotices = settingsNotices,
            RestoreNotices = restore.Notices,
            PlayniteMuteNote = muteNote,
            EndSession = offline
                ? null
                : new EndSessionService(
                    quitCloser,
                    new WindowsEndSessionPlaynite(),
                    playniteGame,
                    status,
                    TimeProvider.System,
                    Task.Delay,
                    diagnosticLog),
            NowPlaying = new NowPlayingReader(
                playniteGame,
                new CurtainCoverStore(CoverFolder(paths.Settings), diagnosticLog),
                gameNames.ConfirmedProcessId),
        };

        if (offline)
        {
            // E37a: no audio recovery or watcher, no pipe, no log reader, no watchdog, no controller.
            return host;
        }

        // Q4b: a mute this app left behind (crash) is undone at start and when Playnite plays again.
        await playniteAudio.RecoverAsync().ConfigureAwait(false);
        var audioWatcher = new PlayniteAudioSessionWatcher(() =>
        {
            // F-10: the log tells whether the event arrived (the recovery then logs what it did).
            diagnosticLog.Write(DiagnosticLevel.Info, "audio", DiagnosticEvents.AudioNewSession, "Nova sessão de áudio do Playnite.");
            RecoverAudioAsync().Observe(diagnosticLog, "audio", "recover the sound of Playnite");
        });

        // Its own task, so an error does not go back to Windows, which is the one calling, and get lost.
        async Task RecoverAudioAsync() => await playniteAudio.RecoverAsync().ConfigureAwait(false);
        int watchedDevices = await audioWatcher.StartAsync().ConfigureAwait(false);
        diagnosticLog.Write(
            DiagnosticLevel.Info,
            "audio",
            DiagnosticEvents.AudioWatcherStarted,
            watchedDevices > 0
                ? $"Vigia do áudio do Playnite ligada em {watchedDevices} saída(s) de som."
                : "Vigia do áudio do Playnite não iniciou (nenhuma saída de som ativa).");
        if (watchedDevices > 0)
        {
            host._audioWatcher = audioWatcher;
        }
        else
        {
            audioWatcher.Dispose();
        }

        if (uiTestGamepad is not null)
        {
            // --ui-test (TA5): a scripted controller, and nothing that would end the stand-in stream
            // (no Sunshine is running, so the watchdog would put the PC back at once). The controller
            // watcher does run, so the overlay is opened by its combo like in a real stream (UX3).
            host.GamepadReader = uiTestGamepad;
            host.StartControllerWatcher();
            return host;
        }

        pipeServer.Start();
        host.StartPlayniteRescue();
        host.StartLogMonitor();
        host.StartWatchdog();
        host.StartSilentLaunchers(silentLaunchers);
        host.StartControllerWatcher();
        return host;
    }

    /// <summary>Where the files of one host live: the user's own folders, or a test folder.</summary>
    private sealed record AppPaths(string Settings, string Snapshot, string Paused, string Devices);

    internal static ProcessReading ReadOwnProcess()
    {
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        return new ProcessReading(process.TotalProcessorTime, process.WorkingSet64);
    }

    /// <summary>
    /// Builds the text of a diagnostic report from what is on disk right now (settings.json,
    /// app.log, the Sunshine log) and the description the user typed. Already redacted; it
    /// only returns the text, writing it to a file is the caller's job.
    /// </summary>
    public string BuildDiagnosticReport(string? description)
    {
        string? sunshineLogPath = Settings.Current.SunshineLogPath;
        return DiagnosticReportBuilder.Build(new DiagnosticReportInput
        {
            GeneratedAt = DateTimeOffset.Now,
            AppVersion = AppVersion,
            OsVersion = Environment.OSVersion.Version.ToString(),
            Description = description,
            SettingsJson = DiagnosticFiles.ReadText(SettingsFile),
            StartupProblems = StartupProblems,
            AppLogLines = DiagnosticFiles.ReadLastLines(FileDiagnosticLog.DefaultPath, DiagnosticReportBuilder.AppLogLineLimit),
            SunshineLogPath = sunshineLogPath,
            SunshineLogLines = string.IsNullOrWhiteSpace(sunshineLogPath)
                ? null
                : DiagnosticFiles.ReadLastLines(sunshineLogPath, DiagnosticReportBuilder.SunshineLogLineLimit),
        });
    }

    /// <summary>
    /// Saves a settings change to settings.json and puts it into use: the pipe handler and
    /// the log monitor read the new values from then on, and the log reader is restarted
    /// when its path changed. Serialized, so two quick edits never interleave. Throws
    /// <see cref="IOException"/> / <see cref="UnauthorizedAccessException"/> when the file
    /// cannot be written (nothing is applied then) and
    /// <see cref="InvalidOperationException"/> when the result would be invalid.
    /// </summary>
    public async Task UpdateSettingsAsync(Func<AppSettings, AppSettings> change, CancellationToken cancellationToken)
    {
        await _updateGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var previous = Settings.Current;
            var updated = change(previous);

            var validation = SettingsValidator.Validate(updated);
            if (!validation.IsValid)
            {
                throw new SettingsRejectedException(string.Join(' ', validation.Errors));
            }

            // Saved before it is used: a failed write must not leave the app running with
            // settings that the next start would not find.
            await _settingsService.SaveAsync(SettingsFile, updated, cancellationToken).ConfigureAwait(false);
            Settings.Publish(updated);

            if (!string.Equals(previous.SunshineLogPath, updated.SunshineLogPath, StringComparison.Ordinal))
            {
                await StopLogMonitorAsync().ConfigureAwait(false);
                StartLogMonitor();
            }
        }
        finally
        {
            _updateGate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        // A paused game must never outlive the app.
        await Pause.ResumeAsync("the app is closing", CancellationToken.None).ConfigureAwait(false);
        await _stopping.CancelAsync().ConfigureAwait(false);
        await StopLogMonitorAsync().ConfigureAwait(false);
        if (_watchdogTask is not null)
        {
            await _watchdogTask.ConfigureAwait(false);
        }

        if (_silentLaunchersTask is not null)
        {
            await _silentLaunchersTask.ConfigureAwait(false);
        }

        if (_triggerWatchTask is not null)
        {
            await _triggerWatchTask.ConfigureAwait(false);
        }

        if (_gamepadCheckTask is not null)
        {
            await _gamepadCheckTask.ConfigureAwait(false);
        }

        if (_controllerTask is not null)
        {
            await _controllerTask.ConfigureAwait(false);
        }

        await _pipeServer.DisposeAsync().ConfigureAwait(false);
        _handler.Dispose();
        Devices.Dispose();
        _updateGate.Dispose();
        Pause.Dispose();
        _audioWatcher?.Dispose();
        _rescueWatch?.Dispose();
        _stopping.Dispose();
    }

    /// <summary>Restores the environment by itself when Sunshine stops in the middle of a
    /// session (docs/adr/0013-sunshine-encerrado-restaura.md). Runs whether or not the log
    /// path is set: it only looks at the snapshot and the process list.</summary>
    private void StartWatchdog()
    {
        var watchdog = new SunshineProcessWatchdog(new SunshineProcessProbe(), _handler, _store, TimeProvider.System, _diagnosticLog);
        var token = _stopping.Token;
        _watchdogTask = SafeFire.RunLoopAsync(() => watchdog.RunAsync(SunshineProcessWatchdog.DefaultInterval, token), _diagnosticLog, "watchdog", "watch the Sunshine process");
    }

    /// <summary>The delayed close of the launchers the app opened (E24), also for a close left over from a run that
    /// ended before it was due.</summary>
    private void StartSilentLaunchers(SilentLaunchersModule module)
    {
        var token = _stopping.Token;
        _silentLaunchersTask = SafeFire.RunLoopAsync(() => module.RunAsync(token), _diagnosticLog, "launcher", "close the launchers the app opened");
    }

    /// <summary>Started by the app once the tray is there to show the warning, not by
    /// <see cref="StartAsync"/>: the first check must not run before anyone is listening.</summary>
    public void StartTriggerWatch()
    {
        var token = _stopping.Token;
        _triggerWatchTask = SafeFire.RunLoopAsync(() => MissingTrigger.RunAsync(MissingTriggerWatch.DefaultInterval, token), _diagnosticLog, "trigger", "look for the Trigger");
        _gamepadCheckTask = SafeFire.RunLoopAsync(() => VirtualGamepad.RunAsync(VirtualGamepadCheck.DefaultInterval, token), _diagnosticLog, "gamepad", "check the virtual controller");
    }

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

    /// <summary>Reads the controllers during a session and runs the action behind each combo
    /// the user turned on (docs/adr/0015-overlay-pelo-controle.md). Today that is closing the
    /// game in the foreground (docs/adr/0016-fechar-jogo-pelo-controle.md); the overlay joins
    /// later. Outside a session, or with no combo turned on, it does nothing but look once a
    /// second.</summary>
    /// <summary>E12d: the request file of Playnite's menu item. Watched by a file system event; one look now drops a
    /// request left from before the app opened (too old to run).</summary>
    private void StartPlayniteRescue()
    {
        var request = new FilePlayniteRescueRequest();
        var service = new PlayniteRescueService(
            request,
            TimeProvider.System,
            _diagnosticLog,
            async ct => (await RestoreNowAsync(ct).ConfigureAwait(false)).Ok,
            result => PlayniteRescued?.Invoke(result));
        void Run() => Fire(service.HandleAsync(CancellationToken.None), "playnite", "menu restore");
        _rescueWatch = request.Watch(Run);
        Run();
    }

    private void StartControllerWatcher()
    {
        var watcher = new ControllerWatcher(GamepadReader, _store, Settings, TimeProvider.System, _diagnosticLog, new SnapshotActiveProfileSource(_store));
        _watcher = watcher;
        var closeGame = new CloseGameService(
            _gameWindows,
            new WindowsProcessController(),
            Settings,
            Status,
            Live,
            TimeProvider.System,
            _diagnosticLog,
            new WindowsElevatedGameCloser());
        CloseGame = closeGame;
        var token = _stopping.Token;

        // The watcher's loop must keep reading the controller while a game is being closed
        // (the wait for the game can take seconds), so the action runs on its own task; the
        // service lets only one round run at a time.
        watcher.ComboHoldStarted += (combo, slot) =>
        {
            if (string.Equals(combo.Id, ControllerSettings.CloseGameComboId, StringComparison.Ordinal))
            {
                // The program in front now is the one the round will be about.
                string? inFront = GetGameForeground().Process?.Name;
                CloseGameAlert.HoldStarted(inFront is null ? null : GameNames.Display(inFront), combo.Hold, combo.Buttons);
            }
            else if (string.Equals(combo.Id, ControllerSettings.OverlayComboId, StringComparison.Ordinal))
            {
                // PV2: the game is found while the combo is held; the opening only checks it (off the watcher's loop).
                Task.Run(() => GameTargets.Prepare(Settings.Current), CancellationToken.None).Observe(_diagnosticLog, "overlay", "find the game while the combo is held");
            }
        };
        watcher.ComboHoldCancelled += (combo, slot) =>
        {
            if (string.Equals(combo.Id, ControllerSettings.CloseGameComboId, StringComparison.Ordinal))
            {
                CloseGameAlert.HoldCancelled();
            }
            else if (string.Equals(combo.Id, ControllerSettings.OverlayComboId, StringComparison.Ordinal))
            {
                GameTargets.Forget();
            }
        };
        watcher.ComboFired += (combo, slot) =>
        {
            if (string.Equals(combo.Id, ControllerSettings.CloseGameComboId, StringComparison.Ordinal))
            {
                CloseGameAlert.HoldCompleted();
                Task.Run(() => RunCloseGameAsync(closeGame, token), CancellationToken.None).Observe(_diagnosticLog, "closeGame", "close game combo");
            }
            else if (string.Equals(combo.Id, ControllerSettings.OverlayComboId, StringComparison.Ordinal))
            {
                OverlayRequested?.Invoke();
            }
        };
        watcher.SessionEnded += closeGame.Reset;
        watcher.SessionEnded += CloseGameAlert.Reset;
        watcher.SessionEnded += () => Pause.ResumeAsync("the stream ended", CancellationToken.None).Observe(_diagnosticLog, "pause", "resume after the stream ended");

        _controllerTask = SafeFire.RunLoopAsync(() => watcher.RunAsync(token), _diagnosticLog, "controller", "read the controllers");
    }

    private async Task RunCloseGameAsync(CloseGameService closeGame, CancellationToken cancellationToken)
    {
        try
        {
            var outcome = await CloseGameRound.RunAsync(Pause, closeGame, cancellationToken).ConfigureAwait(false);
            CloseGameAlert.Completed(outcome with { ProcessName = outcome.ProcessName is null ? null : GameNames.Display(outcome.ProcessName) });
            if (outcome.Result == CloseGameResult.AwaitingConfirmation
                && await closeGame.WatchLateExitAsync(cancellationToken).ConfigureAwait(false) is { } late)
            {
                CloseGameAlert.ClosedLate(GameNames.Display(late));
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _diagnosticLog.Write(DiagnosticLevel.Error, "closeGame", DiagnosticEvents.CloseGameFailed, "failed: " + ex.Message);
            CloseGameAlert.Reset();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The app is shutting down.
        }
    }

    private void StartLogMonitor()
    {
        var current = Settings.Current;
        if (string.IsNullOrWhiteSpace(current.SunshineLogPath))
        {
            return;
        }

        LogLevel = SunshineLogLevelCheck.Evaluate(SunshineLogSampler.Read(current.SunshineLogPath));

        _monitorStopping = CancellationTokenSource.CreateLinkedTokenSource(_stopping.Token);
        var token = _monitorStopping.Token;

        var source = new SunshineLogFileSource(current.SunshineLogPath, current.Timing.LogPollIntervalMs);
        var monitor = new SunshineSessionMonitor(source, _handler, _store, Settings, _diagnosticLog);
        monitor.StreamEnded += CountStreamEnd;
        _monitorTask = SafeFire.RunLoopAsync(() => monitor.RunAsync(token), _diagnosticLog, "monitor", "read the Sunshine log");
    }

    private async Task StopLogMonitorAsync()
    {
        LogLevel = LogLevelVerdict.Unknown;
        if (_monitorStopping is null || _monitorTask is null)
        {
            return;
        }

        await _monitorStopping.CancelAsync().ConfigureAwait(false);
        await _monitorTask.ConfigureAwait(false);
        _monitorStopping.Dispose();
        _monitorStopping = null;
        _monitorTask = null;
    }
}

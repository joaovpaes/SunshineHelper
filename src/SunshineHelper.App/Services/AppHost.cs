using System.IO;
using SunshineHelper.Application.Audio;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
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
using SunshineHelper.Domain.Settings;
using SunshineHelper.Infrastructure.Audio;
using SunshineHelper.Infrastructure.Channel;
using SunshineHelper.Infrastructure.CloseGame;
using SunshineHelper.Infrastructure.Controller;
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

namespace SunshineHelper.App.Services;

/// <summary>
/// The composition root: builds the real modules, orchestrator, pipe channel and log
/// monitor and keeps them running for the life of the app (docs/adr/0006-hospedagem-do-app.md).
/// Order matters at startup: settings first, then recovery of a session a previous run
/// left behind, and only then the pipe — so a client connecting during recovery never
/// races with it.
/// This file makes the pieces. What stays on while the app is open is in <c>AppHost.Running.cs</c>; what the overlay asks
/// for, in <c>AppHost.Overlay.cs</c>; the curtain, in <c>AppHost.Curtain.cs</c>; the files, in <c>AppHost.Files.cs</c>.
/// </summary>
internal sealed partial class AppHost : IAsyncDisposable, ICrashRecoveryTarget, IOverlayServices
{
    private readonly CancellationTokenSource _stopping = new();
    private readonly TriggerChannelHandler _handler;
    private readonly NamedPipeChannelServer _pipeServer;
    private readonly SettingsService _settingsService;
    private readonly ISessionSnapshotStore _store;
    private readonly IDiagnosticLog _diagnosticLog;
    private readonly IPlayniteGameReader _playniteGame;
    private readonly SemaphoreSlim _updateGate = new(1, 1);
    private readonly IGameWindowController _gameWindows;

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

    /// <summary>The open game for the card of the overlay's home screen (E27a).</summary>
    public NowPlayingReader? NowPlaying { get; init; }

    /// <summary>RTSS's statistics, for the overlay's row and the session's snapshot (I32).</summary>
    private static readonly RtssOsd _rtssOsd = new();

    /// <summary>The mouse pointer, for the overlay's "Mouse" row and the session's snapshot (I41).</summary>
    private static readonly SessionCursor _sessionCursor = new(new WindowsSystemCursor());

    /// <summary>"End session" of the overlay (I43a, ADR 0068); null in the offline host.</summary>
    internal EndSessionService? EndSession { get; init; }

    /// <summary>Follows a game that was asked to close, and ends it when it is stuck (CE1).</summary>
    internal LeavingGameWait? LeavingGame { get; init; }

    /// <summary>What the on-screen alert of the close-game combo should show (held, cancelled,
    /// result). Fed from the controller thread; <see cref="CloseGameAlertHost"/> draws it.</summary>
    public CloseGameAlertModel CloseGameAlert { get; } = new();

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

    /// <summary>Starts work no one waits for (a button handler) and logs a failure (M13c).</summary>
    internal void Fire(Task task, string area, string what) => task.Observe(_diagnosticLog, area, what);

    /// <summary>Writes a line to the app log, for the parts of the UI that have something to
    /// say about a stream (the overlay's focus, for one).</summary>
    public void Log(DiagnosticLevel level, string source, string message) =>
        _diagnosticLog.Write(level, source, message);

    public void Log(DiagnosticLevel level, string source, DiagnosticEvent logEvent, string message) =>
        _diagnosticLog.Write(level, source, logEvent, message);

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

    /// <summary>What the Sunshine log level looks like, judged when the log reader starts.
    /// <see cref="LogLevelVerdict.Insufficient"/> means /cancel and /resume would never
    /// show up; the app only says so, it never edits Sunshine's configuration.</summary>
    public LogLevelVerdict LogLevel { get; private set; } = LogLevelVerdict.Unknown;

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

        // What the session hides of Windows, which the desktop mode shows for a while (CE5, ADR 0070).
        var hideTaskbar = new HideTaskbarModule(new WindowsTaskbar(), new FeatureFlags(settings), diagnosticLog);
        var blackBackdrop = backdrop is null ? null : new SessionBackdropModule(backdrop, new FeatureFlags(settings), diagnosticLog);
        var hideCursor = new HideCursorModule(_sessionCursor, new FeatureFlags(settings), diagnosticLog);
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
                    hideTaskbar,
                    .. (blackBackdrop is null ? Array.Empty<IEnvironmentModule>() : [blackBackdrop]),
                    playniteInput,
                    new RtssOsdModule(_rtssOsd, diagnosticLog),
                    hideCursor,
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

        // CE1: one wait for the game that was asked to close, whoever asked it.
        var leavingGame = new LeavingGameWait(
            gameWindows,
            new WindowsProcessController(),
            new WindowsElevatedGameCloser(),
            new WindowsGameProcessSearch(),
            settings,
            live,
            () => pause.FrozenProcess,
            TimeProvider.System,
            diagnosticLog);

        // M35: "Quit" in Moonlight asks the game Playnite opened to close.
        var quitCloser = new QuitGameCloser(
            gameTargets,
            gameWindows,
            new WindowsProcessController(),
            new WindowsElevatedGameCloser(),
            settings,
            live,
            TimeProvider.System,
            diagnosticLog,
            leavingGame);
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
            LeavingGame = leavingGame,
            SessionCovers = blackBackdrop is null ? [hideTaskbar, hideCursor] : [hideTaskbar, blackBackdrop, hideCursor],
            EndSession = offline
                ? null
                : new EndSessionService(
                    quitCloser,
                    new WindowsEndSessionPlaynite(),
                    playniteGame,
                    status,
                    TimeProvider.System,
                    Task.Delay,
                    diagnosticLog,
                    new StreamLeftovers(
                        new WindowsStreamGroup(StreamGroupFile.DefaultPath),
                        new WindowsEndSessionPlaynite(),
                        gameWindows,
                        settings,
                        live,
                        gameNames.Display,
                        TimeProvider.System,
                        Task.Delay,
                        diagnosticLog)),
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
        host.StartPlayniteClosedWatch();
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
}

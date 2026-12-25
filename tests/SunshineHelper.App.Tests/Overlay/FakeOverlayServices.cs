using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.DesktopMode;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Settings;
using SunshineHelper.Application.Tests.CloseGame;
using SunshineHelper.Application.Tests.DesktopWindows;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Protocol;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>The app as the overlay sees it: the real services of the Application over a pretend
/// Windows, and a journal of what was asked of the app itself.</summary>
internal sealed class FakeOverlayServices : IOverlayServices, IDisposable
{
    private readonly List<string> _journal;

    public FakeOverlayServices(List<string> journal, FakeGameEnvironment env, FakeSessionSnapshotStore session, FakeTimeProvider time, AppSettings settings)
    {
        _journal = journal;
        Env = env;
        Settings = new CurrentSettingsHolder(settings);
        Status = new SessionStatusReader(session);
        var task = new JournalElevatedTask(journal);
        AdminTask = task;
        Pauser = new JournalPauser(journal);
        var playnite = new NoPlaynite();
        GameNames = new GameNameResolver(playnite, playnite);
        Pause = new GamePauseService(env, Pauser, PausedStore, Settings, Status, time, Lines, task);
        WindowList = new FakeDesktopWindowList(env);
        WindowActions = new WindowActionService(WindowList, env, env, Settings, Status, task, Lines);
        var self = new ProcessIdentity(777, "SunshineHelper", time.Now);
        OverlayFront = new OverlayFrontService(task, () => self, Lines);
        CloseGame = new CloseGameService(env, env, Settings, Status, Live, time, Lines, task);
        GameTargets = new PauseTargetResolver(new GameNameResolver(Playnite.Source, new QuitFakes.FakeLookup()), Playnite.Search);
        Keyboard = new JournalKeyboard(journal);
    }

    public FakeGameEnvironment Env { get; }

    /// <summary>With no log: the lines of a test are the ones of the overlay.</summary>
    public LiveSessionOwner Live { get; } = new(NullDiagnosticLog.Instance);

    public bool PlayniteMuted { get; set; }

    public OverlayGame? Now { get; set; }

    /// <summary>How many times each thing was read: the running programs are looked at in some of them (P13).</summary>
    public Dictionary<string, int> Reads { get; } = [];

    /// <summary>When set, the open game answers only after this is completed.</summary>
    public TaskCompletionSource? GameHold { get; set; }

    /// <summary>What happens when a row of the overlay asks for something, before it is done.</summary>
    public Action? OnRow { get; set; }

    public async Task<OverlayGame?> CurrentGameAsync()
    {
        CountRead("game");
        if (GameHold is { } hold)
        {
            await hold.Task;
        }

        return Now;
    }

    private void CountRead(string what) => Reads[what] = Reads.GetValueOrDefault(what) + 1;

    public RtssWarning Rtss { get; set; }

    public Task<RtssWarning> ReadRtssAsync()
    {
        CountRead("rtss");
        return Task.FromResult(Rtss);
    }

    /// <summary>RTSS's statistics (I32); null = RTSS closed.</summary>
    public bool? RtssOsd { get; set; }

    /// <summary>False: RTSS keeps the statistics as they are.</summary>
    public bool RtssOsdAccepts { get; set; } = true;

    public Task<bool?> ReadRtssOsdAsync()
    {
        CountRead("statistics");
        return Task.FromResult(RtssOsd);
    }

    public Task<bool?> SetRtssOsdAsync(bool visible)
    {
        _journal.Add("app:rtss-osd " + (visible ? "on" : "off"));
        OnRow?.Invoke();
        if (RtssOsdAccepts && RtssOsd is not null)
        {
            RtssOsd = visible;
        }

        return Task.FromResult(RtssOsd);
    }

    /// <summary>The mouse pointer (I41b); null = no session that can undo a change.</summary>
    public bool? CursorHidden { get; set; }

    /// <summary>False: Windows keeps the pointer as it is.</summary>
    public bool CursorAccepts { get; set; } = true;

    public Task<bool?> SetCursorHiddenAsync(bool hidden)
    {
        _journal.Add("app:cursor " + (hidden ? "hide" : "show"));
        OnRow?.Invoke();
        if (CursorAccepts && CursorHidden is not null)
        {
            CursorHidden = hidden;
        }

        return Task.FromResult(CursorHidden);
    }

    /// <summary>Whether the launch-wait gate runs (I43a).</summary>
    public bool CanEnd { get; set; }

    public EndSessionOutcome EndResult { get; set; } = new(EndSessionResult.Ended);

    public Task<bool> CanEndSessionAsync()
    {
        CountRead("end-session");
        return Task.FromResult(CanEnd);
    }

    /// <summary>What the desktop mode answers (CE5).</summary>
    public DesktopModeResult DesktopAnswer { get; set; } = DesktopModeResult.Opened;

    /// <summary>What happens while the desktop mode opens.</summary>
    public Action? OnDesktop { get; set; }

    public Task<DesktopModeResult> OpenDesktopModeAsync(CancellationToken cancellationToken)
    {
        _journal.Add("app:desktop");
        OnDesktop?.Invoke();
        return Task.FromResult(DesktopAnswer);
    }

    public Task LeaveDesktopModeAsync(string why, CancellationToken cancellationToken)
    {
        _journal.Add("app:leave-desktop");
        Live.DesktopClosed();
        return Task.CompletedTask;
    }

    /// <summary>What did not work at the start of the stream (PV10); taken once, like the app does.</summary>
    public List<UserNotice> StartNotices { get; } = [];

    public IReadOnlyList<UserNotice> TakeStartNotices()
    {
        UserNotice[] taken = [.. StartNotices];
        StartNotices.Clear();
        return taken;
    }

    /// <summary>When set, ending the session fails with it.</summary>
    public Exception? EndError { get; set; }

    /// <summary>What happens while the session ends.</summary>
    public Action? OnEnd { get; set; }

    public Task<EndSessionOutcome> EndSessionAsync(CancellationToken cancellationToken)
    {
        _journal.Add("app:end-session");
        OnEnd?.Invoke();
        return EndError is { } error ? Task.FromException<EndSessionOutcome>(error) : Task.FromResult(EndResult);
    }

    /// <summary>False: the request to start RTSS is refused.</summary>
    public bool OpenRtssAccepted { get; set; } = true;

    public Task<bool> OpenRtssAsync()
    {
        _journal.Add("app:open-rtss");
        OnRow?.Invoke();
        return Task.FromResult(OpenRtssAccepted);
    }

    public JournalElevatedTask AdminTask { get; }

    public JournalPauser Pauser { get; }

    public HoldableStore PausedStore { get; } = new();

    public FakeDesktopWindowList WindowList { get; }

    public FakeGamepad Gamepad { get; } = new();

    public JournalKeyboard Keyboard { get; }

    public ListDiagnosticLog Lines { get; } = new();

    public CurrentSettingsHolder Settings { get; }

    public GameNameResolver GameNames { get; }

    public SessionStatusReader Status { get; }

    public GamePauseService Pause { get; }

    public WindowActionService WindowActions { get; }

    public OverlayFrontService OverlayFront { get; }

    public PlayniteOverlayQuiet? PlayniteQuiet { get; set; }

    /// <summary>Null in a test: the app could not make the service.</summary>
    public CloseGameService? CloseGame { get; set; }

    /// <summary>What Playnite says about the game and the programs it can find (E19c-2).</summary>
    public QuitFakes Playnite { get; } = new();

    public PauseTargetResolver? GameTargets { get; }

    public CloseGameAlertModel? CloseGameAlert { get; } = new();

    public IGamepadReader GamepadReader => Gamepad;

    public IKeyboardSender KeyboardSender => Keyboard;

    public ForegroundWindow GetGameForeground()
    {
        _journal.Add("read:game-front");
        return Env.Foreground;
    }

    public void Log(DiagnosticLevel level, string source, string message) => Lines.Write(level, source, message);

    public void Log(DiagnosticLevel level, string source, DiagnosticEvent logEvent, string message) => Lines.Write(level, source, logEvent, message);

    /// <summary>What marking a problem answers; it runs off the test's thread.</summary>
    public Func<ProblemMark> MarkAnswer { get; set; } = () => new ProblemMark(true, "problema-test", "-", 0, false);

    public ProblemMark MarkProblem(ProblemOrigin origin)
    {
        _journal.Add("app:mark-problem:" + origin);
        return MarkAnswer();
    }

    public int StreamEndCount { get; set; }

    /// <summary>What "Restore now" answers; it may throw.</summary>
    public Func<ChannelResponse> RestoreAnswer { get; set; } = () => new ChannelResponse { Ok = true };

    /// <summary>When set, a restore and a change answer only after this is completed (a slow screen).</summary>
    public TaskCompletionSource? Hold { get; set; }

    public async Task<ChannelResponse> RestoreNowAsync(CancellationToken cancellationToken)
    {
        _journal.Add("app:restore");
        if (Hold is { } hold)
        {
            await hold.Task;
        }

        return RestoreAnswer();
    }

    /// <summary>What happens while the session changes; it may throw.</summary>
    public Action? OnChange { get; set; }

    /// <summary>What the session answers to a change.</summary>
    public SessionChangeStatus ChangeStatus { get; set; } = SessionChangeStatus.Changed;

    /// <summary>Why the session refused the change.</summary>
    public string? ChangeMessage { get; set; }

    /// <summary>What did not go right in a change that went ahead, in words for the person.</summary>
    public List<UserNotice> ChangeNotices { get; } = [];

    /// <summary>When set, the settings file cannot be written.</summary>
    public Exception? SaveError { get; set; }

    public async Task<SessionChangeResult> ChangeEnvironmentAsync(string sessionId, ActiveEnvironment active, CancellationToken cancellationToken)
    {
        _journal.Add("app:change:" + active.ProfileId);
        if (Hold is { } hold)
        {
            await hold.Task;
        }

        OnChange?.Invoke();
        return new SessionChangeResult { Status = ChangeStatus, ErrorMessage = ChangeMessage, Elapsed = TimeSpan.Zero, Notices = [.. ChangeNotices] };
    }

    /// <summary>What happens when the settings are asked to be written, before anything is.</summary>
    public Action? OnSave { get; set; }

    /// <summary>When set, the settings are written only after this is completed (a slow disk).</summary>
    public TaskCompletionSource? SaveHold { get; set; }

    public async Task UpdateSettingsAsync(Func<AppSettings, AppSettings> change, CancellationToken cancellationToken)
    {
        OnSave?.Invoke();
        if (SaveHold is { } hold)
        {
            await hold.Task;
        }

        if (SaveError is { } error)
        {
            throw error;
        }

        Settings.Publish(change(Settings.Current));
    }

    /// <summary>How many times the combos were suspended, and how many of those are still.</summary>
    public int SuspendedNow { get; private set; }

    public int SuspendCount { get; private set; }

    public IDisposable SuspendCombos()
    {
        SuspendCount++;
        SuspendedNow++;
        return new Resume(this);
    }

    private sealed class Resume(FakeOverlayServices owner) : IDisposable
    {
        public void Dispose() => owner.SuspendedNow--;
    }

    public void Dispose() => Pause.Dispose();
}

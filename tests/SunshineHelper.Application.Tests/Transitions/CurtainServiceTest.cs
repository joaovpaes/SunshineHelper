using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.CloseGame;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>The base of the tests of <see cref="CurtainService"/>: a pretend screen, Playnite and one game. Each file has one
/// subject; REF8 added the ones that record what the curtain does today, before the refactor.</summary>
public abstract class CurtainServiceTest : ICurtainSurface, IPlayniteNoticeSource, IWindowCoverage, ICurtainWindows, ICurtainCovers, IGameWindowWatch
{
    private protected static readonly DateTimeOffset _start = new(2026, 12, 12, 20, 0, 0, TimeSpan.Zero);
    private protected readonly FakeGameEnvironment _env = new();
    private protected readonly QuitFakes _fakes = new();
    private protected readonly FakeTimeProvider _time = new(_start);
    private protected readonly FakeCurrentSettingsProvider _settings = new(Settings());
    private protected readonly List<string> _screen = [];
    private protected readonly LiveSessionOwner _live;
    private protected readonly CurtainService _service;
    private protected readonly ProcessIdentity _playnite;
    private protected readonly ProcessIdentity _game;
    private protected CurtainView? _view;
    private protected string? _notice;
    private protected bool _covers = true;
    private protected bool _question;
    private protected int _minimized;
    private protected int _restored;
    private protected readonly List<nint> _restoredWindows = [];
    private protected Task<bool>? _focusing;
    private protected CurtainCover _found = CurtainCover.Generated;
    private protected readonly List<string> _asked = [];
    private protected readonly List<string> _kept = [];
    private protected readonly ListDiagnosticLog _log = new();
    private protected readonly List<string> _watches = [];
    private protected readonly List<string> _playniteWatches = [];
    private protected Action? _windowGone;
    private protected Action? _playniteGone;
    private protected bool _minimizeWorks = true;
    private protected bool _restoreWorks = true;
    private protected TaskCompletionSource<bool>? _restoring;
    private protected readonly List<string> _images = [];
    private protected readonly FakeSignal _signal = new();
    private protected readonly FakeStorePrograms _programs = new();
    private protected bool _gate = true;
    private protected readonly GameNameResolver _names;
    private protected readonly SessionCursor _cursor = new(new SessionCursorTests.FakeCursor());

    protected CurtainServiceTest()
    {
        _names = new GameNameResolver(_fakes.Source, new QuitFakes.FakeLookup());
        _live = new LiveSessionOwner(_log);
        _service = new CurtainService(
            this,
            this,
            this,
            _env,
            _env,
            _fakes.Search,
            new PauseTargetResolver(_names, _fakes.Search),
            _settings,
            this,
            this,
            _time,
            _log,
            this,
            _signal,
            new LauncherIdentifier(_programs),
            _live,
            () => _gate,
            _cursor);
        _cursor.Arm();
        _cursor.Hide();
        _playnite = _env.Start(100, "Playnite.FullscreenApp", _start);
        _game = _env.Start(200, "Charlie", _start);
    }

    /// <summary>What the overlay asks before it ends the session: whether the curtain covers it (I43b, ADR 0068).</summary>
    private protected bool CoversEndSession => _live.Current.Stream is { Curtain: true };

    /// <summary>A game started by Playnite whose window is in front: the curtain of its start left and the window is watched.</summary>
    private protected void GameInFrontAfterStart()
    {
        StreamingWithoutCurtain();
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));
        Notice("starting");
        _env.Focus(_game);
        _service.Tick();
        _service.Tick();
        _screen[^1].ShouldBe("hide");
    }

    IDisposable IGameWindowWatch.Watch(ProcessIdentity process, nint window, Action gone)
    {
        // Playnite's window is watched in every stream with the curtain (I43c): kept apart from the game's.
        bool playnite = process.Name.StartsWith("Playnite", StringComparison.Ordinal);
        List<string> watches = playnite ? _playniteWatches : _watches;
        watches.Add($"watch:{process.Name}:{window}");
        _windowGone = gone;
        _playniteGone = playnite ? gone : _playniteGone;
        return new Stop(() => watches.Add("stop"));
    }

    private protected sealed class Stop(Action action) : IDisposable
    {
        public void Dispose() => action();
    }

    private protected sealed class FakeSignal : IPlayniteGameReader
    {
        public bool Open { get; set; }

        public bool GameIsOpen() => Open;

        /// <summary>What the file says; null when it cannot be read.</summary>
        public PlayniteGameRecord? Game { get; set; }

        /// <summary>A file left behind by a Playnite that is gone is never asked about: <see cref="Open"/> comes first.</summary>
        public PlayniteGameRecord? GameThatMayBeOpen() => Open ? Game : throw new InvalidOperationException("no game is open");

        public IDisposable Watch(Action changed) => throw new NotSupportedException();
    }

    private protected List<string> LauncherLines() =>
        [.. _log.Entries.Where(entry => entry.Message.StartsWith("game from ", StringComparison.Ordinal)).Select(entry => entry.Message)];

    CurtainCover ICurtainCovers.Pick(string game, string coverPath, int processId)
    {
        _asked.Add($"{game}|{coverPath}|{processId}");
        return _found;
    }

    string? ICurtainCovers.CardImage(string fileName)
    {
        _images.Add(fileName);
        return fileName == "gone.jpg" ? null : $@"C:\cards\{fileName}";
    }

    void ICurtainCovers.KeepIcon(string game, int processId) => _kept.Add($"{game}|{processId}");

    void ICurtainSurface.ShowRetracted() => _screen.Add("retracted");

    void ICurtainSurface.HideRetracted() => _screen.Add("no-retracted");

    Task<bool> ICurtainWindows.FocusAsync(ProcessIdentity process)
    {
        bool answer = ((IGameWindowController)_env).BringToFront(process);
        return _focusing ?? Task.FromResult(answer);
    }

    bool ICurtainWindows.Minimize(nint window)
    {
        _minimized++;
        return _minimizeWorks;
    }

    Task<bool> ICurtainWindows.RestoreAsync(nint window)
    {
        _restored++;
        _restoredWindows.Add(window);
        return _restoring?.Task ?? Task.FromResult(_restoreWorks);
    }

    void ICurtainSurface.Show(CurtainView view) => Draw("show", view);

    void ICurtainSurface.Update(CurtainView view) => Draw("update", view);

    void ICurtainSurface.Hide() => _screen.Add("hide");

    void ICurtainSurface.NoticeTimeout() => _screen.Add("timeout");

    string? IPlayniteNoticeSource.Read() => _notice;

    bool IWindowCoverage.CoversItsMonitor(nint window) => _covers;

    bool IWindowCoverage.IsQuestion(nint window) => _question;

    IDisposable IPlayniteNoticeSource.Watch(Action changed) => throw new NotSupportedException();

    /// <param name="oldSwitch">The value of <c>transitions.curtain</c>, removed by PV13f, still in an old file.</param>
    private protected static AppSettings Settings(bool? oldSwitch = null) => AppSettings.CreateDefault() with
    {
        Launcher = new LauncherSettings { ProcessNames = ["Playnite.FullscreenApp"] },
        Features = oldSwitch is { } value
            ? new FeatureSettings { Flags = new Dictionary<string, bool> { ["transitions.curtain"] = value } }
            : new FeatureSettings(),
    };

    /// <summary>The curtain as it was before the way out (CE2): <c>transitions.curtainExit</c> off.</summary>
    private protected void WithoutTheWayOut() =>
        _settings.Current = Settings() with { Features = new FeatureSettings().With(FeatureCatalog.CurtainExitKey, false) };

    private protected string[] NoticeLines() =>
        [.. _log.Entries.Where(entry => entry.Message.StartsWith("notice", StringComparison.Ordinal)).Select(entry => entry.Message)];

    /// <summary>The button, after the bar was on screen long enough for one to count.</summary>
    private protected void Press(GamepadButtons button, double after = 2)
    {
        _service.Buttons(GamepadButtons.None);
        _time.Now += TimeSpan.FromSeconds(after);
        _service.Buttons(button);
    }

    private protected void WatchingPlaynite()
    {
        _settings.Current = Settings();
        StreamingWithoutCurtain();
    }

    private protected void PlayniteCloses()
    {
        _env.Foreground = ForegroundWindow.Nothing;
        _windowGone!();
    }

    private protected string[] Steps() => [.. _view!.Steps.Select(step => step.Text + ":" + step.State)];

    private protected void Draw(string what, CurtainView view)
    {
        _screen.Add(what);
        _view = view;
    }

    private protected void Connect(ProfileCurtainSettings? curtain = null) => _service.StreamStarting(
        "Tablet",
        new ClientProfile { Id = "sofa", Name = "Sofá", Display = new() { Resolution = new() { Mode = ProfileValueMode.FollowClient }, Hdr = new() { Mode = ProfileValueMode.FollowClient }, FpsLimit = new() { Mode = ProfileValueMode.FollowClient } }, Curtain = curtain ?? new() },
        new DesiredEnvironment { Resolution = new Resolution(1920, 1080), Hdr = true, FpsLimit = 60 });

    /// <summary>A stream whose connection curtain already left.</summary>
    private protected void StreamingWithoutCurtain()
    {
        Connect();
        _env.Focus(_playnite);
        _service.Tick();
        _service.Tick();
        _screen.Clear();
    }

    private protected sealed class FakeStorePrograms : ILauncherPrograms
    {
        public int Owned { get; set; }

        public int Asked { get; private set; }

        public bool Owns(CurtainLauncher launcher, int processId)
        {
            Asked++;
            return launcher == CurtainLauncher.Rockstar && processId == Owned;
        }

        public string? PathOf(CurtainLauncher launcher) => null;

        public ProcessIdentity? Start(string path, string arguments) => null;

        public bool IsGameRunning(CurtainLauncher launcher) => false;
    }

    /// <summary>A game start with Steam in front long enough for the curtain to ask.</summary>
    private protected void AskAboutSteam()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        KeepSteamInFront();
    }

    private protected void KeepSteamInFront()
    {
        _env.Focus(_env.Start(300, "steam", _start));
        for (int i = 0; i <= 8; i++)
        {
            _service.Tick();
            _time.Now += TimeSpan.FromSeconds(1);
        }
    }

    /// <summary>Two readings with the same window in front: what the curtain needs to be sure of it.</summary>
    private protected void TickTwice()
    {
        _service.Tick();
        _service.Tick();
    }

    private protected void Notice(
        string kind, DateTimeOffset? at = null, string cover = "", string name = "Delta", string source = "Steam", string folder = @"C:\Games\Delta")
    {
        _notice = "{ \"schemaVersion\": 1, \"event\": \"" + kind + "\", \"name\": \"" + name + "\", \"source\": \"" + source + "\", \"installDirectory\": \""
            + folder.Replace("\\", "\\\\", StringComparison.Ordinal) + "\", \"coverPath\": \"" + cover + "\", \"at\": \""
            + (at ?? _time.Now).ToString("O") + "\" }";
        _service.NoticeChanged();
    }
}

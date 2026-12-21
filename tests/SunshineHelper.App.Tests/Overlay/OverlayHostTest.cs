using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.CloseGame;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>
/// The base of the characterization tests of <see cref="OverlaySession"/> (ROADMAP PC2a): a stream
/// is on, a game is in front, and the overlay takes the focus and pauses the game. The tests
/// record what the host does today, in order, so Q1 can move the code without changing it.
/// </summary>
public abstract class OverlayHostTest : IDisposable
{
    protected const int GameWindow = 2000;
    protected const int OtherWindow = 3000;

    private static readonly DateTimeOffset _sessionStart = new(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);

    private readonly SynchronizationContext? _previousContext = SynchronizationContext.Current;
    private readonly FakeTimeProvider _time = new(_sessionStart.AddMinutes(30));
    private OverlaySession? _host;
    private FakeOverlayServices? _services;

    protected OverlayHostTest()
    {
        // Without a context, what follows a wait runs inside Advance, on the test's thread.
        SynchronizationContext.SetSynchronizationContext(null);

        var request = TestProfiles.Request();
        SessionStore.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _sessionStart, [], "tv-4k", "Sala")
                .WithState(SessionState.Applied)
                .WithActive(ActiveEnvironment.FromProfile(TestProfiles.FollowClient(), request)));

        Game = Env.Start(200, "Charlie", _sessionStart.AddMinutes(1));
        Other = Env.Start(300, "chrome", _sessionStart.AddHours(-1));
        Env.Focus(Game);

        Clock = new FakeOverlayClock(_time);
        Desktop = new FakeOverlayDesktop(Journal, Env) { Foreground = GameWindow, ForegroundProcessId = Game.Id };
    }

    internal List<string> Journal { get; } = [];

    internal FakeGameEnvironment Env { get; } = new();

    internal FakeSessionSnapshotStore SessionStore { get; } = new();

    internal ProcessIdentity Game { get; }

    internal ProcessIdentity Other { get; }

    internal FakeOverlayClock Clock { get; }

    internal FakeOverlayDesktop Desktop { get; }

    internal OverlaySession Host => _host ?? throw new InvalidOperationException("Start first.");

    internal FakeOverlayServices Services => _services ?? throw new InvalidOperationException("Start first.");

    internal FakeOverlaySurface Surface => Desktop.Surface!;

    internal FakeTicker Frame => Clock.Tickers[0];

    internal FakeTicker HoldTimer => Clock.Tickers[1];

    /// <summary>Makes the host, not open yet.</summary>
    internal void Start(bool pauseGame = true, bool takeFocus = true, bool freezeFirst = false, bool markProblem = false, bool inputThread = false, bool backToPlaynite = false, bool closeGame = false, bool nowPlaying = false, bool rtssWarning = false, int? fpsLimit = null, bool rtssOsd = false, bool oneRun = false, bool unlockBeforeFreeze = false, bool warmUpWindow = false, bool coverGame = false, bool hideCursor = false, bool createProfile = false, bool endSession = false, string clientName = "Sala")
    {
        if (rtssWarning || fpsLimit is not null || clientName != "Sala")
        {
            var request = TestProfiles.Request() with { Name = clientName };
            ActiveEnvironment active = ActiveEnvironment.FromProfile(TestProfiles.FollowClient(), request);
            SessionStore.Content = SessionSnapshotSerializer.Serialize(
                SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _sessionStart, [], "tv-4k", clientName)
                    .WithState(SessionState.Applied)
                    .WithActive(active with { Environment = active.Environment with { FpsLimit = fpsLimit } }));
        }

        var other = TestProfiles.FollowClient() with { Id = "quarto", Name = "Quarto" };
        var settings = AppSettings.CreateDefault() with
        {
            Profiles = [TestProfiles.FollowClient(), other],
            // With a name of their own: the factory names are read from the app's resources,
            // which ShortcutNames still asks WPF for directly.
            Shortcuts = new ShortcutsSettings { Items = [.. new ShortcutsSettings().Effective().Select(shortcut => shortcut with { Name = shortcut.Id })] },
            Features = new FeatureSettings().With(FeatureCatalog.FreezeFirstKey, freezeFirst).With(FeatureCatalog.MarkProblemKey, markProblem).With(FeatureCatalog.InputThreadKey, inputThread).With(FeatureCatalog.BackToPlayniteKey, backToPlaynite).With(FeatureCatalog.CloseGameFromOverlayKey, closeGame).With(FeatureCatalog.NowPlayingKey, nowPlaying).With(FeatureCatalog.RtssWarningKey, rtssWarning).With(FeatureCatalog.RtssOsdToggleKey, rtssOsd).With(FeatureCatalog.FreezeAndFrontKey, oneRun).With(FeatureCatalog.UnlockBeforeFreezeKey, unlockBeforeFreeze).With(FeatureCatalog.WarmUpWindowKey, warmUpWindow).With(FeatureCatalog.CoverGameKey, coverGame).With(FeatureCatalog.HideCursorKey, hideCursor).With(FeatureCatalog.CreateProfileKey, createProfile).With(FeatureCatalog.EndSessionKey, endSession),
            Launcher = backToPlaynite ? new LauncherSettings { ProcessNames = ["Playnite.FullscreenApp"] } : new LauncherSettings(),
            Controller = new ControllerSettings { Overlay = new OverlaySettings { PauseGame = pauseGame, TakeFocus = takeFocus } },
        };
        _services = new FakeOverlayServices(Journal, Env, SessionStore, _time, settings);
        _host = new OverlaySession(_services, Desktop, Clock);
    }

    /// <summary>Opens the overlay over the game and lets the first tick read the session.</summary>
    internal void OpenReady(bool pauseGame = true, bool takeFocus = true)
    {
        Start(pauseGame, takeFocus);
        Host.Open();
        Step();
        Journal.Clear();
    }

    internal void Show(ProcessIdentity process, nint handle, bool elevated = false) =>
        Services.WindowList.Windows.Add(new DesktopWindow(handle, "Título", process, elevated, false));

    /// <summary>One frame of the overlay.</summary>
    internal void Step()
    {
        Clock.Advance(TimeSpan.FromMilliseconds(16));
        Frame.Fire();
    }

    /// <summary>A button down for one frame, then up.</summary>
    internal void Press(GamepadButtons button)
    {
        Services.Gamepad.Held = button;
        Step();
        Services.Gamepad.Held = GamepadButtons.None;
        Step();
    }

    /// <summary>Goes to the screen of <paramref name="item"/>, moves down to it and presses A.</summary>
    internal void Choose(OverlayItem item)
    {
        if (OverlayModel.ItemsOf(OverlayScreen.Problem).Contains(item))
        {
            GoTo(OverlayScreen.Problem);
        }

        for (int i = 0; i < OverlayModel.Items.Count && Surface.Model!.Selected != item; i++)
        {
            Press(GamepadButtons.DPadDown);
        }

        Surface.Model!.Selected.ShouldBe(item);
        Press(GamepadButtons.A);
    }

    /// <summary>Goes to a tab with RB, like a thumb would.</summary>
    internal void GoTo(OverlayScreen screen)
    {
        for (int i = 0; i < OverlayModel.Tabs.Count && Surface.Model!.Screen != screen; i++)
        {
            Press(GamepadButtons.RightShoulder);
        }

        Surface.Model!.Screen.ShouldBe(screen);
    }

    internal bool Logged(string text) =>
        Services.Lines.Entries.Any(entry => entry.Message.Contains(text, StringComparison.Ordinal));

    internal bool Warned(string text) => Services.Lines.Contains(DiagnosticLevel.Warning, text);

    public void Dispose()
    {
        _services?.Dispose();
        SynchronizationContext.SetSynchronizationContext(_previousContext);
        GC.SuppressFinalize(this);
    }
}

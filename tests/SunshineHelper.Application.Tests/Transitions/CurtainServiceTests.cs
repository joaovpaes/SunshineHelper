using Shouldly;
using SunshineHelper.Application.Audio;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.CloseGame;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

public class CurtainServiceTests : ICurtainSurface, IPlayniteNoticeSource, IWindowCoverage, ICurtainWindows, ICurtainCovers, IGameWindowWatch
{
    private static readonly DateTimeOffset _start = new(2026, 12, 12, 20, 0, 0, TimeSpan.Zero);

    private readonly FakeGameEnvironment _env = new();
    private readonly QuitFakes _fakes = new();
    private readonly FakeTimeProvider _time = new(_start);
    private readonly FakeCurrentSettingsProvider _settings = new(Settings());
    private readonly List<string> _screen = [];
    private readonly CurtainService _service;
    private readonly ProcessIdentity _playnite;
    private readonly ProcessIdentity _game;
    private CurtainView? _view;
    private string? _notice;
    private bool _covers = true;
    private bool _question;
    private int _minimized;
    private int _restored;
    private Task<bool>? _focusing;
    private CurtainCover _found = CurtainCover.Generated;
    private readonly List<string> _asked = [];
    private readonly List<string> _kept = [];
    private readonly ListDiagnosticLog _log = new();
    private readonly List<string> _watches = [];
    private readonly List<string> _playniteWatches = [];
    private Action? _windowGone;
    private readonly FakeSignal _signal = new();
    private readonly FakeStorePrograms _programs = new();
    private bool _gate = true;
    private readonly GameNameResolver _names;
    private readonly SessionCursor _cursor = new(new SessionCursorTests.FakeCursor());

    public CurtainServiceTests()
    {
        _names = new GameNameResolver(_fakes.Source, new QuitFakes.FakeLookup());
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
            () => _gate,
            _cursor);
        _cursor.Arm();
        _cursor.Hide();
        _playnite = _env.Start(100, "Playnite.FullscreenApp", _start);
        _game = _env.Start(200, "Charlie", _start);
    }

    [Fact]
    public void Connection_covers_until_Playnite_is_in_front_twice()
    {
        Connect();

        _screen.ShouldBe(["show"]);
        _view!.Kind.ShouldBe(CurtainKind.Connect);
        _view.Steps.Select(step => step.Text).ShouldBe([CurtainStepText.Resolution, CurtainStepText.HdrOn, CurtainStepText.FpsLimit, CurtainStepText.PlayniteFullScreen]);
        _view.Steps[0].Argument.ShouldBe("1920 × 1080");

        _service.StreamApplied(true);
        _view.Steps[0].State.ShouldBe(CurtainStepState.Done);

        _env.Focus(_playnite);
        _service.Tick();
        _service.IsActive.ShouldBeTrue();
        _service.Tick();

        _screen.ShouldBe(["show", "update", "hide"]);
        _service.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void Resuming_with_the_game_open_leaves_once_the_session_is_applied()
    {
        _fakes.Record(@"C:\Games\Delta");
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: true));
        Connect();
        _env.Focus(_game);

        _service.Tick();
        _service.Tick();
        _service.IsActive.ShouldBeTrue("the screen may still be changing");

        _service.StreamApplied(true);
        _service.Tick();
        _service.Tick();

        _screen[^1].ShouldBe("hide");
        _log.Entries.ShouldContain(entry => entry.Message == "left: the running game is in front");
    }

    [Fact]
    public void Connecting_does_not_leave_for_a_program_that_is_not_the_running_game()
    {
        _fakes.Record(@"C:\Games\Delta");
        Connect();
        _service.StreamApplied(true);
        _env.Focus(_game);

        _service.Tick();
        _service.Tick();

        _service.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void The_loading_picture_of_Playnite_does_not_count_as_ready()
    {
        Connect();
        _env.Focus(_playnite);
        _covers = false;

        _service.Tick();
        _service.Tick();
        _service.IsActive.ShouldBeTrue("the desktop still shows around the loading picture");

        _covers = true;
        _service.Tick();
        _service.Tick();

        _screen.ShouldBe(["show", "hide"]);
    }

    [Fact]
    public void A_question_of_Playnite_in_front_sends_the_curtain_away_at_once()
    {
        Connect();
        _env.Focus(_playnite);
        _covers = false;
        _question = true;

        _service.Tick();

        _screen.ShouldBe(["show", "hide"]);
        _service.IsActive.ShouldBeFalse();
        _log.Entries.ShouldContain(entry => entry.Message == "left: a window asks something (Playnite.FullscreenApp)");
    }

    [Fact]
    public void A_question_of_a_known_store_still_goes_the_store_way()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_env.Start(300, "steam", _start));
        _question = true;

        _service.Tick();

        _minimized.ShouldBe(1);
        _service.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void Giving_up_says_what_was_in_front()
    {
        Connect();
        _env.Focus(_playnite);
        _covers = false;

        _time.Now += TimeSpan.FromSeconds(60);
        _service.Tick();

        _log.Entries.ShouldContain(entry => entry.Message == "gave up waiting (Connect); in front: Playnite.FullscreenApp");
    }

    [Fact]
    public void A_profile_without_curtain_gets_none_at_all()
    {
        Connect(new() { Show = false });
        _env.Focus(_playnite);
        Notice("starting");
        _service.CloseStarted("Charlie");
        Notice("stopped");

        _screen.ShouldBeEmpty();
        _service.IsActive.ShouldBeFalse();
        _log.Entries.ShouldContain(entry => entry.Message.Contains("not watched"));
    }

    [Fact]
    public void A_session_without_curtain_takes_away_one_left_up()
    {
        Connect();

        Connect(new() { Show = false });

        _screen.ShouldBe(["show", "hide"]);
    }

    [Fact]
    public void The_connection_curtain_carries_the_card_of_the_profile()
    {
        Connect(new() { IconId = "laptop", ColorId = 3 });

        _view!.Card.ShouldBe(new CurtainCard("laptop", 3, null));
    }

    [Theory]
    [InlineData("mine.jpg", @"C:\cards\mine.jpg")]
    [InlineData("gone.jpg", null)]
    public void An_image_card_carries_the_picture_when_it_is_there(string file, string? path)
    {
        Connect(new() { Kind = CurtainCardKind.Image, ImageFile = file });

        _view!.Card!.ImagePath.ShouldBe(path);
    }

    [Fact]
    public void A_game_curtain_has_no_device_card()
    {
        StreamingWithoutCurtain();

        Notice("starting");

        _view!.Card.ShouldBeNull();
    }

    [Fact]
    public void A_failed_apply_takes_the_curtain_away()
    {
        Connect();

        _service.StreamApplied(false);

        _screen.ShouldBe(["show", "hide"]);
    }

    [Fact]
    public void The_limit_leaves_with_a_notice()
    {
        Connect();

        _time.Now += TimeSpan.FromSeconds(61);
        _service.Tick();

        _screen.ShouldBe(["show", "timeout", "hide"]);
    }

    [Fact]
    public void An_old_curtain_switch_set_to_off_no_longer_turns_it_off()
    {
        _settings.Current = Settings(oldSwitch: false);

        Connect();

        _screen.ShouldBe(["show"]);
    }

    [Fact]
    public void A_game_start_waits_for_the_window_of_the_install_folder()
    {
        StreamingWithoutCurtain();
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));

        Notice("starting");

        _view!.Kind.ShouldBe(CurtainKind.Launch);
        _view.Game.ShouldBe("Delta");
        _view.Source.ShouldBe("Steam");

        _service.Tick();
        _service.IsActive.ShouldBeTrue("Playnite is still in front");

        _env.Focus(_game);
        _service.Tick();
        _service.Tick();

        _screen[^1].ShouldBe("hide");
    }

    [Fact]
    public void A_launcher_window_never_counts_as_the_game()
    {
        StreamingWithoutCurtain();
        ProcessIdentity launcher = _env.Start(300, "gamingservicesui", _start);
        _fakes.Search.InFolder.Add(new FoundProcess(launcher, 1, Elevated: false));
        Notice("starting");

        _env.Focus(launcher);
        _service.Tick();
        _service.Tick();

        _service.IsActive.ShouldBeTrue("a launcher is not the game");
    }

    [Fact]
    public void A_game_in_a_window_counts_only_after_staying_in_front()
    {
        StreamingWithoutCurtain();
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));
        Notice("starting");
        _env.Focus(_game);
        _covers = false;

        _service.Tick();
        _time.Now += TimeSpan.FromSeconds(4);
        _service.Tick();
        _service.IsActive.ShouldBeTrue("many games open in a window just before going full screen");

        _time.Now += TimeSpan.FromSeconds(1);
        _service.Tick();
        _service.Tick();

        _screen[^1].ShouldBe("hide");
    }

    [Fact]
    public void A_cancelled_start_goes_back_to_Playnite()
    {
        StreamingWithoutCurtain();
        Notice("starting");

        Notice("cancelled");

        _view!.Kind.ShouldBe(CurtainKind.BackToPlaynite);
        _env.Calls.ShouldContain("front:Playnite.FullscreenApp");
    }

    [Theory]
    [InlineData(-11)]
    [InlineData(-60)]
    public void An_old_notice_is_ignored(int seconds)
    {
        StreamingWithoutCurtain();

        Notice("starting", _start.AddSeconds(seconds));

        _screen.ShouldBeEmpty();
    }

    [Fact]
    public void Without_a_stream_a_notice_or_a_close_shows_nothing()
    {
        Notice("starting");
        _service.CloseStarted("Delta");

        _screen.ShouldBeEmpty();
    }

    [Fact]
    public void A_game_that_ends_with_Playnite_already_in_front_needs_no_curtain()
    {
        StreamingWithoutCurtain();
        _env.Focus(_playnite);

        Notice("stopped");

        _screen.ShouldBeEmpty();
    }

    [Fact]
    public void A_game_that_ends_by_itself_is_covered()
    {
        StreamingWithoutCurtain();
        _env.Focus(_game);

        Notice("stopped");

        _view!.Kind.ShouldBe(CurtainKind.GameEnded);
    }

    [Fact]
    public void Closing_a_game_brings_Playnite_and_leaves_when_it_is_in_front()
    {
        StreamingWithoutCurtain();
        _env.Focus(_game);

        _service.CloseStarted("Delta");
        _view!.Kind.ShouldBe(CurtainKind.Close);
        _service.CloseSettled(true);

        _env.Calls.ShouldContain("front:Playnite.FullscreenApp");
        _env.Focus(_playnite);
        _service.Tick();
        _service.Tick();
        _screen[^1].ShouldBe("hide");
    }

    [Fact]
    public void Closing_a_game_Playnite_started_waits_for_its_running_screen_to_go()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _service.CloseStarted("Delta");
        _service.CloseSettled(true);
        _env.Focus(_playnite);

        _service.Tick();
        _service.Tick();
        _service.IsActive.ShouldBeTrue("Playnite still shows the game running");

        Notice("stopped");
        _service.Tick();
        _service.Tick();
        _service.IsActive.ShouldBeTrue("the screen is still fading out");

        _time.Now += CurtainService.RunningScreenFade;
        _service.Tick();
        _service.Tick();

        _screen[^1].ShouldBe("hide");
        _view!.Kind.ShouldBe(CurtainKind.Close);
    }

    [Fact]
    public void Closing_a_game_after_resuming_the_stream_still_waits_for_the_running_screen_to_go()
    {
        // D-CORTINA-FECHAR-APOS-RETOMADA: Playnite said "starting" in the stream before the pause.
        StreamingWithoutCurtain();
        Notice("starting");
        _signal.Open = true;
        _service.StreamEnded();
        StreamingWithoutCurtain();

        _service.CloseStarted("Delta");
        _service.CloseSettled(true);
        _env.Focus(_playnite);
        _service.Tick();
        _service.Tick();
        _service.IsActive.ShouldBeTrue("Playnite still shows the game running");

        Notice("stopped");
        _time.Now += CurtainService.RunningScreenFade;
        _service.Tick();
        _service.Tick();

        _screen[^1].ShouldBe("hide");
        _log.Entries.ShouldContain(entry => entry.Message == "the stream starts with a game open in Playnite");
    }

    [Fact]
    public void A_start_said_by_a_Playnite_that_is_gone_does_not_hold_the_next_stream()
    {
        // No stream was on, and that Playnite closed without saying the game stopped.
        Notice("starting");
        StreamingWithoutCurtain();

        _service.CloseStarted("Delta");
        _service.CloseSettled(true);
        _env.Focus(_playnite);
        _service.Tick();
        _service.Tick();

        _screen[^1].ShouldBe("hide");
    }

    [Fact]
    public void A_game_that_stays_open_is_not_left_covered()
    {
        StreamingWithoutCurtain();
        _service.CloseStarted("Delta");

        _service.CloseSettled(false);

        _screen.ShouldBe(["show", "hide"]);
    }

    [Fact]
    public void A_game_still_closing_after_the_wait_stays_covered_up_to_the_limit()
    {
        StreamingWithoutCurtain();
        _env.Focus(_game);
        _service.CloseStarted("Delta");

        _time.Now += TimeSpan.FromSeconds(5);
        _service.CloseSettled(false, stillClosing: true);
        _time.Now += TimeSpan.FromSeconds(30);
        _service.Tick();

        _screen.ShouldBe(["show"]);

        _time.Now += TimeSpan.FromSeconds(10);
        _service.Tick();

        _screen[^1].ShouldBe("hide");
    }

    [Fact]
    public void A_window_the_closed_game_left_in_front_gives_way_to_Playnite_and_the_curtain_leaves_without_a_notice()
    {
        // D-CORTINA-JANELA-NA-FRENTE (2026-12-21): the game crashed while closing, and its error report stayed in front.
        // That program lives in the game's folder, so Playnite never says the game stopped.
        ClosingAGameFromPlaynite();
        _time.Now += TimeSpan.FromSeconds(5);
        _service.CloseSettled(false, stillClosing: true);
        ProcessIdentity report = _env.Start(300, "CrashReportClient", _start);
        _env.Focus(report);
        _time.Now += TimeSpan.FromSeconds(8);
        _service.Tick();
        AskedForPlaynite().ShouldBe(0, "the game is still closing");

        _service.CloseSettled(true);
        AskedForPlaynite().ShouldBe(1);
        TickFor(TimeSpan.FromSeconds(2));
        AskedForPlaynite().ShouldBe(3, "Windows refused, so it is asked again every second");

        _env.Focus(_playnite);
        TickFor(TimeSpan.FromSeconds(5));
        _service.IsActive.ShouldBeTrue("Playnite says the game stopped some seconds after it left");
        AskedForPlaynite().ShouldBe(3, "it is in front already");

        TickFor(TimeSpan.FromSeconds(2));
        _screen.ShouldBe(["show", "hide"]);
        _env.Running.ShouldContain(report, "nothing is closed");
        _minimized.ShouldBe(0);
        _log.Entries.Count(entry => entry.Message == "asked Playnite to the front again; in front: CrashReportClient").ShouldBe(1);
        _log.Entries.ShouldContain(entry => entry.Message == "left: Playnite is in front but never said the game stopped");
    }

    [Fact]
    public void The_slowest_stopped_notice_is_still_waited_for_with_its_fade()
    {
        ClosingAGameFromPlaynite();
        _service.CloseSettled(true);
        _env.Focus(_playnite);
        TickFor(TimeSpan.FromSeconds(7.25));

        Notice("stopped");
        TickFor(TimeSpan.FromSeconds(1.25));
        _service.IsActive.ShouldBeTrue("its running screen is still fading out");

        TickFor(TimeSpan.FromSeconds(0.5));
        _screen.ShouldBe(["show", "hide"]);
        _log.Entries.ShouldContain(entry => entry.Message == "left: the target is in front");
    }

    [Fact]
    public void A_window_that_never_gives_way_is_uncovered_at_the_limit_counted_from_when_the_game_left()
    {
        ClosingAGameFromPlaynite();
        _time.Now += TimeSpan.FromSeconds(5);
        _service.CloseSettled(false, stillClosing: true);
        _env.Focus(_env.Start(300, "CrashReportClient", _start));
        _service.CloseSettled(true);

        TickFor(CurtainTimings.Default.BackToPlaynite - CurtainService.ReadInterval);
        _screen.ShouldBe(["show"]);
        TickFor(CurtainService.ReadInterval);

        _screen.ShouldBe(["show", "timeout", "hide"]);
    }

    [Fact]
    public void The_overlay_opened_over_the_closing_curtain_keeps_the_focus()
    {
        ClosingAGameFromPlaynite();
        _service.CloseSettled(true);
        _env.Focus(_env.Start(Environment.ProcessId, "SunshineHelper", _start));

        TickFor(TimeSpan.FromSeconds(3));

        AskedForPlaynite().ShouldBe(1);
    }

    [Fact]
    public void Without_Playnite_there_is_nothing_to_ask_nor_to_write()
    {
        ClosingAGameFromPlaynite();
        _env.Running.Remove(_playnite);
        _env.Focus(_env.Start(300, "CrashReportClient", _start));
        _service.CloseSettled(true);

        TickFor(TimeSpan.FromSeconds(3));

        AskedForPlaynite().ShouldBe(0);
        _log.Entries.ShouldNotContain(entry => entry.Message.StartsWith("asked Playnite", StringComparison.Ordinal));
    }

    [Fact]
    public void A_request_for_the_front_that_is_still_running_is_not_doubled()
    {
        // A store in front is answered at every reading, and a request Windows refuses takes longer than that.
        var running = new TaskCompletionSource<bool>();
        ClosingAGameFromPlaynite();
        _focusing = running.Task;
        _env.Focus(_env.Start(300, "steam", _start));

        TickFor(TimeSpan.FromSeconds(1));
        AskedForPlaynite().ShouldBe(1);

        running.SetResult(false);
        TickFor(CurtainService.ReadInterval);
        AskedForPlaynite().ShouldBe(2);
    }

    /// <summary>A game Playnite started is in front, and the person asked to close it.</summary>
    private void ClosingAGameFromPlaynite()
    {
        GameInFrontAfterStart();
        _screen.Clear();
        _env.Calls.Clear();
        _service.CloseStarted("Delta");
    }

    private int AskedForPlaynite() => _env.Calls.Count(call => call == "front:Playnite.FullscreenApp");

    /// <summary>Reads the window in front like the app does, for <paramref name="time"/>.</summary>
    private void TickFor(TimeSpan time)
    {
        for (TimeSpan passed = TimeSpan.Zero; passed < time; passed += CurtainService.ReadInterval)
        {
            _time.Now += CurtainService.ReadInterval;
            _service.Tick();
        }
    }

    [Fact]
    public void The_end_of_the_stream_takes_it_away_at_once()
    {
        Connect();

        _service.StreamEnded();

        _screen.ShouldBe(["show", "hide"]);
    }

    [Fact]
    public void A_launcher_in_the_way_is_minimized_and_never_closed()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_env.Start(300, "steamwebhelper", _start));

        _service.Tick();

        _minimized.ShouldBe(1);
        _env.Calls.ShouldNotContain(call => call.StartsWith("close:", StringComparison.Ordinal));
        _service.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void A_store_that_waits_for_Play_is_asked_about_at_once_and_not_minimized()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_env.Start(300, "Riot Client", _start));

        _service.Tick();

        _view!.Attention.ShouldBe(CurtainLauncher.Riot);
        _minimized.ShouldBe(0);
    }

    [Fact]
    public void A_shared_program_name_is_a_store_only_when_it_runs_from_the_store_folder()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_env.Start(300, "Launcher", _start));

        _service.Tick();
        _service.Tick();
        _minimized.ShouldBe(0, "some game's own launcher");
        _programs.Asked.ShouldBe(1, "one answer per program is enough");

        _programs.Owned = 301;
        _env.Focus(_env.Start(301, "Launcher", _start));
        _service.Tick();
        _minimized.ShouldBe(1);
    }

    [Fact]
    public void Minimizing_a_launcher_while_connecting_brings_Playnite_back()
    {
        Connect();
        _env.Focus(_env.Start(300, "steam", _start));

        _service.Tick();

        _env.Calls.ShouldContain("front:Playnite.FullscreenApp");
    }

    [Fact]
    public void A_launcher_that_keeps_coming_back_is_asked_about()
    {
        AskAboutSteam();

        _view!.Attention.ShouldBe(CurtainLauncher.Steam);
        _service.NeedsController.ShouldBeTrue();
        _screen[^1].ShouldBe("update");
    }

    [Fact]
    public void A_button_already_held_does_not_answer_the_question()
    {
        AskAboutSteam();

        _service.Buttons(GamepadButtons.A);
        _service.Buttons(GamepadButtons.A);

        _service.NeedsController.ShouldBeTrue();
    }

    [Fact]
    public void B_keeps_waiting_and_drops_the_question()
    {
        AskAboutSteam();

        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.B);

        _view!.Attention.ShouldBeNull();
        _service.NeedsController.ShouldBeFalse();
        _screen[^1].ShouldBe("update");
    }

    [Fact]
    public void A_shows_the_launcher_and_the_curtain_comes_back_by_itself()
    {
        AskAboutSteam();
        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.A);
        _screen.TakeLast(2).ShouldBe(["hide", "retracted"]);
        int minimized = _minimized;

        _service.Tick();
        _minimized.ShouldBe(minimized, "the person is using it");

        _env.Focus(_playnite);
        _time.Now += TimeSpan.FromSeconds(3);
        _service.Tick();

        _screen.TakeLast(2).ShouldBe(["show", "no-retracted"]);
        _view!.Attention.ShouldBeNull();
    }

    [Fact]
    public void A_hidden_store_is_asked_about_after_20_seconds_and_A_restores_its_window()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_env.Start(300, "steam", _start));
        _service.Tick();
        _env.Focus(_playnite);

        _time.Now += TimeSpan.FromSeconds(20);
        _service.Tick();

        _view!.Attention.ShouldBe(CurtainLauncher.Steam);
        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.A);

        _restored.ShouldBe(1);
        _screen.TakeLast(2).ShouldBe(["hide", "retracted"]);
    }

    // D-LAUNCHER-SEM-MOUSE: the person was sent to a window that only the mouse can answer.
    [Fact]
    public void The_mouse_shows_only_while_the_person_deals_with_the_launcher()
    {
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));
        AskAboutSteam();
        _cursor.State.ShouldBe(true, "the controller answers the curtain's own question");
        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.A);
        _cursor.State.ShouldBe(false);

        _service.Tick();
        _cursor.State.ShouldBe(false, "the store is still in front");

        _env.Focus(_game);
        _service.Tick();
        _service.Tick();
        _service.IsActive.ShouldBeFalse();
        _cursor.State.ShouldBe(true);
        _log.Entries.Count(entry => entry.Message.StartsWith("cursor: ", StringComparison.Ordinal)).ShouldBe(2);
    }

    [Fact]
    public void A_question_of_Windows_after_the_launcher_keeps_the_mouse_until_the_next_curtain()
    {
        AskAboutSteam();
        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.A);
        _env.Focus(_env.Start(301, "setup", _start));
        _question = true;
        _service.Tick();

        _service.IsActive.ShouldBeFalse();
        _cursor.State.ShouldBe(false);

        _question = false;
        Notice("starting");
        _cursor.State.ShouldBe(true);
    }

    [Fact]
    public void A_question_that_sends_the_curtain_away_shows_the_mouse()
    {
        Connect();
        _env.Focus(_playnite);
        _covers = false;
        _question = true;

        _service.Tick();

        _cursor.State.ShouldBe(false);
    }

    [Fact]
    public void B_keeps_the_mouse_hidden()
    {
        AskAboutSteam();
        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.B);

        _cursor.State.ShouldBe(true);
    }

    [Fact]
    public void The_end_of_the_stream_takes_the_retracted_label_away()
    {
        AskAboutSteam();
        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.A);

        _service.StreamEnded();

        _screen[^1].ShouldBe("no-retracted");
    }

    [Fact]
    public void A_game_card_takes_the_cover_Playnite_sent_and_keeps_it_when_closing()
    {
        StreamingWithoutCurtain();
        _found = new(CurtainCoverSource.Playnite, "copy.jpg");

        Notice("starting", cover: "cover.png");

        _view!.Cover.ShouldBe(_found);
        _asked.ShouldBe(["Delta|cover.png|0"]);

        _found = CurtainCover.Generated;
        _service.CloseStarted("Delta", "Charlie");

        _asked.Count.ShouldBe(1, "a curtain that is up never swaps the card of the same game");
        _view.Cover!.Source.ShouldBe(CurtainCoverSource.Playnite);

        _service.CloseSettled(false);
        _service.CloseStarted("Delta", "Charlie");

        _asked[^1].ShouldBe("Delta|cover.png|200");
        _log.Entries.ShouldContain(entry => entry.Message == "capa: playnite");
        _log.Entries.ShouldNotContain(entry => entry.Message.Contains("cover.png", StringComparison.Ordinal));
    }

    [Fact]
    public void The_icon_of_a_game_without_a_cover_is_kept_when_it_comes_to_the_front()
    {
        StreamingWithoutCurtain();
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));
        Notice("starting");
        _env.Focus(_game);

        _service.Tick();

        _kept.ShouldBe(["Delta|200"]);
    }

    [Fact]
    public void The_connection_card_is_the_device_and_asks_for_no_cover()
    {
        Connect();

        _view!.Cover.ShouldBeNull();
        _asked.ShouldBeEmpty();
    }

    [Fact]
    public void A_game_that_ends_logs_its_store_and_the_launcher_windows_that_got_in_front()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        ProcessIdentity steam = _env.Start(300, "steam", _start);
        _env.Focus(steam);
        _service.Tick();
        _service.Tick();
        _env.Focus(_playnite);
        _service.Tick();
        _env.Focus(steam);
        _service.Tick();

        Notice("stopped");

        LauncherLines().ShouldBe(["game from 'Steam'; launcher window in front: Steam x2"]);
    }

    [Theory]
    [InlineData("cancelled")]
    [InlineData("stopped")]
    public void A_game_with_no_launcher_window_logs_none(string end)
    {
        StreamingWithoutCurtain();
        Notice("starting");

        Notice(end);
        _service.StreamEnded();

        LauncherLines().ShouldBe(["game from 'Steam'; launcher window in front: none"]);
    }

    [Fact]
    public void A_stream_that_ends_with_the_game_open_still_logs_it()
    {
        StreamingWithoutCurtain();
        Notice("starting");

        _service.StreamEnded();

        LauncherLines().Count.ShouldBe(1);
    }

    [Fact]
    public void With_the_curtain_off_the_launcher_window_is_not_watched()
    {
        Connect(new() { Show = false });
        Notice("starting");

        Notice("stopped");

        LauncherLines().ShouldBe(["game from 'Steam'; launcher window in front: not watched"]);
    }

    [Fact]
    public void The_game_window_is_watched_once_the_curtain_of_its_start_leaves()
    {
        GameInFrontAfterStart();

        _watches.ShouldBe(["watch:Charlie:2000"]);
    }

    [Fact]
    public void A_game_window_that_goes_with_Playnite_in_front_covers_until_Playnite_says_it_stopped()
    {
        GameInFrontAfterStart();
        _env.Focus(_playnite);

        _windowGone!();

        _view!.Kind.ShouldBe(CurtainKind.GameEnded);
        _screen[^1].ShouldBe("show");
        _service.Tick();
        _service.Tick();
        _service.IsActive.ShouldBeTrue("Playnite still shows the game as running");

        Notice("stopped");
        _service.Tick();
        _service.Tick();
        _service.IsActive.ShouldBeTrue("its running screen is still fading out");

        _time.Now += CurtainService.RunningScreenFade;
        _service.Tick();
        _service.Tick();

        _screen[^1].ShouldBe("hide");
        _log.Entries.ShouldContain(entry => entry.Message.StartsWith("game window gone", StringComparison.Ordinal));
    }

    [Fact]
    public void A_stopped_notice_with_the_watched_game_still_in_front_covers_nothing_and_keeps_watching()
    {
        GameInFrontAfterStart();
        int drawn = _screen.Count;

        Notice("stopped");
        _service.Tick();

        _screen.Count.ShouldBe(drawn);
        _service.IsActive.ShouldBeFalse();
        _watches.ShouldBe(["watch:Charlie:2000"]);

        // The game really ends later: the watched window goes with Playnite in front, and the curtain covers.
        _time.Now += CurtainService.RunningScreenFade;
        _env.Focus(_playnite);
        _windowGone!();

        _view!.Kind.ShouldBe(CurtainKind.GameEnded);
        _service.Tick();
        _service.Tick();
        _screen[^1].ShouldBe("hide");
    }

    [Fact]
    public void A_game_that_restarts_itself_takes_the_curtain_away_when_it_comes_back()
    {
        // D-CORTINA-JOGO-REINICIA: a game restarts to apply its settings (Bloodborne): its window goes, Playnite shows
        // for a moment, and the same game comes back as a new process. The curtain leaves and watches the new window.
        GameInFrontAfterStart();
        _env.Focus(_playnite);
        _windowGone!();
        _view!.Kind.ShouldBe(CurtainKind.GameEnded);

        _env.Focus(_env.Start(201, "Charlie", _start));
        _service.Tick();
        _service.Tick();

        _screen[^1].ShouldBe("hide");
        _service.IsActive.ShouldBeFalse();
        _watches[^1].ShouldStartWith("watch:Charlie:");
        _log.Entries.ShouldContain(entry => entry.Message.Contains("the game came back", StringComparison.Ordinal));
    }

    [Fact]
    public void Another_program_in_front_after_the_game_went_keeps_the_curtain()
    {
        GameInFrontAfterStart();
        _env.Focus(_playnite);
        _windowGone!();

        _env.Focus(_env.Start(301, "Delta", _start));
        _service.Tick();
        _service.Tick();

        _service.IsActive.ShouldBeTrue();
        _view!.Kind.ShouldBe(CurtainKind.GameEnded);
    }

    [Fact]
    public void The_notice_that_comes_after_the_window_does_not_draw_the_curtain_again()
    {
        GameInFrontAfterStart();
        _env.Focus(_playnite);
        _windowGone!();
        int drawn = _screen.Count;

        Notice("stopped");

        _screen.Count.ShouldBe(drawn);
    }

    [Fact]
    public void A_window_that_goes_while_the_game_is_still_in_front_is_not_the_end()
    {
        GameInFrontAfterStart();

        _windowGone!();

        _screen[^1].ShouldBe("hide");
        _service.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void The_name_Playnite_gave_the_game_is_kept_for_the_program_that_shows_up_in_front()
    {
        GameInFrontAfterStart();

        _names.Resolve("Charlie").ShouldBe("Delta");
    }

    [Fact]
    public void Asking_to_close_the_game_stops_watching_its_window()
    {
        GameInFrontAfterStart();

        _service.CloseStarted("Delta");

        _watches.ShouldBe(["watch:Charlie:2000", "stop"]);
    }

    [Fact]
    public void The_end_of_the_stream_stops_watching_the_window()
    {
        GameInFrontAfterStart();

        _service.StreamEnded();

        _watches.ShouldBe(["watch:Charlie:2000", "stop"]);
    }

    /// <summary>A game started by Playnite whose window is in front: the curtain of its start left and the window is watched.</summary>
    private void GameInFrontAfterStart()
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
        List<string> watches = process.Name.StartsWith("Playnite", StringComparison.Ordinal) ? _playniteWatches : _watches;
        watches.Add($"watch:{process.Name}:{window}");
        _windowGone = gone;
        return new Stop(() => watches.Add("stop"));
    }

    private sealed class Stop(Action action) : IDisposable
    {
        public void Dispose() => action();
    }

    private sealed class FakeSignal : IPlayniteGameSignal
    {
        public bool Open { get; set; }

        public bool GameIsOpen() => Open;

        public IDisposable Watch(Action changed) => throw new NotSupportedException();
    }

    private List<string> LauncherLines() =>
        [.. _log.Entries.Where(entry => entry.Message.StartsWith("game from ", StringComparison.Ordinal)).Select(entry => entry.Message)];

    CurtainCover ICurtainCovers.Pick(string game, string coverPath, int processId)
    {
        _asked.Add($"{game}|{coverPath}|{processId}");
        return _found;
    }

    string? ICurtainCovers.CardImage(string fileName) => fileName == "gone.jpg" ? null : $@"C:\cards\{fileName}";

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
        return true;
    }

    bool ICurtainWindows.Restore(nint window)
    {
        _restored++;
        return true;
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
    private static AppSettings Settings(bool? oldSwitch = null) => AppSettings.CreateDefault() with
    {
        Launcher = new LauncherSettings { ProcessNames = ["Playnite.FullscreenApp"] },
        Features = oldSwitch is { } value
            ? new FeatureSettings { Flags = new Dictionary<string, bool> { ["transitions.curtain"] = value } }
            : new FeatureSettings(),
    };

    private string[] NoticeLines() =>
        [.. _log.Entries.Where(entry => entry.Message.StartsWith("notice", StringComparison.Ordinal)).Select(entry => entry.Message)];

    [Fact]
    public void Every_Playnite_notice_leaves_a_line_saying_what_was_done_with_it()
    {
        _notice = null;
        _service.NoticeChanged();
        _notice = "{ broken";
        _service.NoticeChanged();
        Notice("starting", _time.Now - TimeSpan.FromSeconds(30));
        Notice("cancelled");
        StreamingWithoutCurtain();
        Notice("starting");
        _service.NoticeChanged(); // the watcher fires more than once for one write

        NoticeLines().ShouldBe(
        [
            "notice ignored: the file could not be read",
            "notice ignored: not understood",
            "notice ignored: Starting is 30 s old",
            "notice: Cancelled (no stream)",
            "notice: Starting",
        ]);
    }

    [Fact]
    public void A_notice_with_the_curtain_off_says_so()
    {
        Connect(new() { Show = false });

        Notice("starting");

        NoticeLines().ShouldBe(["notice: Starting (curtain off)"]);
    }

    // I43b (ADR 0068): one curtain from the A to the end of the stream.
    [Fact]
    public void Ending_the_session_keeps_one_curtain_until_after_the_stream_ends()
    {
        StreamingWithoutCurtain();
        _env.Focus(_game);

        _service.CoversEndSession.ShouldBeTrue();
        _service.EndSessionStage(EndSessionStage.ClosingGame);
        _view!.Kind.ShouldBe(CurtainKind.EndSession);
        _view.Card.ShouldNotBeNull();
        _view.Cover.ShouldBeNull();
        Steps().ShouldBe(["ClosingGame:Running", "ClosingPlaynite:Pending", "EndingStream:Pending"]);

        Notice("stopped");
        _time.Now += TimeSpan.FromSeconds(3);
        _env.Focus(_playnite);
        _service.Tick();
        _service.Tick();
        _service.IsActive.ShouldBeTrue("Playnite in front is not the end");

        _service.EndSessionStage(EndSessionStage.ClosingPlaynite);
        Steps().ShouldBe(["GameClosed:Done", "ClosingPlaynite:Running", "EndingStream:Pending"]);
        _service.EndSessionStage(EndSessionStage.EndingStream);
        Steps().ShouldBe(["GameClosed:Done", "PlayniteClosed:Done", "EndingStream:Running"]);
        _service.EndSessionFinished(EndSessionResult.Ended);

        _service.StreamEnded();
        _service.Tick();
        _service.IsActive.ShouldBeTrue("the picture still reaches the device for a moment");
        _time.Now += CurtainTimings.Default.EndTail;
        _service.Tick();

        _screen.ShouldBe(["show", "update", "update", "hide"]);
    }

    [Fact]
    public void Ending_without_a_game_does_not_speak_of_one()
    {
        StreamingWithoutCurtain();

        _service.EndSessionStage(EndSessionStage.ClosingPlaynite);

        Steps().ShouldBe(["ClosingPlaynite:Running", "EndingStream:Pending"]);
    }

    [Theory]
    [InlineData(EndSessionResult.GameStillOpen)]
    [InlineData(EndSessionResult.PlayniteStillOpen)]
    [InlineData(EndSessionResult.NoSession)]
    public void Ending_that_stopped_takes_the_curtain_away_at_once(EndSessionResult result)
    {
        StreamingWithoutCurtain();
        _service.EndSessionStage(EndSessionStage.ClosingGame);

        _service.EndSessionFinished(result);

        _screen.ShouldBe(["show", "hide"]);
    }

    [Fact]
    public void A_later_stage_does_not_bring_back_a_curtain_that_left_for_a_question()
    {
        StreamingWithoutCurtain();
        _service.EndSessionStage(EndSessionStage.ClosingGame);
        _env.Focus(_game);
        _question = true;
        _service.Tick();

        _service.EndSessionStage(EndSessionStage.ClosingPlaynite);

        _screen.ShouldBe(["show", "hide"]);
    }

    [Fact]
    public void With_the_curtain_off_or_no_stream_ending_is_not_covered()
    {
        _service.CoversEndSession.ShouldBeFalse();
        _service.EndSessionStage(EndSessionStage.ClosingPlaynite);

        Connect(new() { Show = false });
        _service.CoversEndSession.ShouldBeFalse();
        _service.EndSessionStage(EndSessionStage.ClosingPlaynite);

        _screen.ShouldBeEmpty();
    }

    // I43c: the person leaves by Playnite's own menu; its window goes ~5 s before the stream ends.
    [Fact]
    public void Leaving_by_Playnites_menu_is_covered_until_after_the_stream_ends()
    {
        WatchingPlaynite();

        PlayniteCloses();

        _view!.Kind.ShouldBe(CurtainKind.PlayniteLeft);
        _view.Card.ShouldNotBeNull();
        _service.EndsSession.ShouldBeTrue();
        Steps().ShouldBe(["ClosingPlaynite:Running", "EndingStream:Pending"]);

        _service.StreamEnded();
        _time.Now += CurtainTimings.Default.EndTail;
        _service.Tick();
        _screen.ShouldBe(["show", "hide"]);
        _log.Entries.ShouldContain(entry => entry.Message == "left: the stream is over");
    }

    [Fact]
    public void A_dialog_of_the_closing_Playnite_does_not_take_the_curtain_away_but_a_new_Playnite_does()
    {
        WatchingPlaynite();
        PlayniteCloses();

        _env.Foreground = new ForegroundWindow(ForegroundStatus.Found, _playnite, 77);
        _service.Tick();
        _service.Tick();
        _service.IsActive.ShouldBeTrue("only its goodbye dialog");

        _env.Focus(_env.Start(101, "Playnite.FullscreenApp", _start));
        _service.Tick();
        _service.Tick();
        _service.IsActive.ShouldBeFalse("Playnite restarted itself");
    }

    [Fact]
    public void Playnites_window_that_goes_with_a_game_open_or_without_the_gate_is_not_the_end()
    {
        WatchingPlaynite();
        _gate = false;
        PlayniteCloses();
        _screen.ShouldBeEmpty();

        _gate = true;
        Notice("starting");
        PlayniteCloses();
        _view!.Kind.ShouldBe(CurtainKind.Launch);
    }

    [Fact]
    public void Playnites_window_that_goes_after_resuming_with_the_game_open_is_not_the_end()
    {
        _signal.Open = true;
        WatchingPlaynite();

        PlayniteCloses();

        _screen.ShouldBeEmpty();
    }

    [Fact]
    public void The_window_of_Playnite_is_no_longer_watched_after_the_stream()
    {
        WatchingPlaynite();

        _service.StreamEnded();

        _playniteWatches.ShouldBe(["watch:Playnite.FullscreenApp:1000", "stop"]);
    }

    private void WatchingPlaynite()
    {
        _settings.Current = Settings();
        StreamingWithoutCurtain();
    }

    private void PlayniteCloses()
    {
        _env.Foreground = ForegroundWindow.Nothing;
        _windowGone!();
    }

    private string[] Steps() => [.. _view!.Steps.Select(step => step.Text + ":" + step.State)];

    private void Draw(string what, CurtainView view)
    {
        _screen.Add(what);
        _view = view;
    }

    private void Connect(ProfileCurtainSettings? curtain = null) => _service.StreamStarting(
        "Tablet",
        new ClientProfile { Id = "sofa", Name = "Sofá", Display = new() { Resolution = new() { Mode = ProfileValueMode.FollowClient }, Hdr = new() { Mode = ProfileValueMode.FollowClient }, FpsLimit = new() { Mode = ProfileValueMode.FollowClient } }, Curtain = curtain ?? new() },
        new DesiredEnvironment { Resolution = new Resolution(1920, 1080), Hdr = true, FpsLimit = 60 });

    /// <summary>A stream whose connection curtain already left.</summary>
    private void StreamingWithoutCurtain()
    {
        Connect();
        _env.Focus(_playnite);
        _service.Tick();
        _service.Tick();
        _screen.Clear();
    }

    /// <summary>A game start with Steam in front long enough for the curtain to ask.</summary>
    private sealed class FakeStorePrograms : ILauncherPrograms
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

    private void AskAboutSteam()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_env.Start(300, "steam", _start));
        for (int i = 0; i <= 8; i++)
        {
            _service.Tick();
            _time.Now += TimeSpan.FromSeconds(1);
        }
    }

    private void Notice(string kind, DateTimeOffset? at = null, string cover = "")
    {
        _notice = "{ \"schemaVersion\": 1, \"event\": \"" + kind + "\", \"name\": \"Delta\", \"source\": \"Steam\", \"installDirectory\": \"C:\\\\Games\\\\Delta\", \"coverPath\": \"" + cover + "\", \"at\": \""
            + (at ?? _time.Now).ToString("O") + "\" }";
        _service.NoticeChanged();
    }
}

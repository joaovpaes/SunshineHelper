using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>REF8: which window counts as the game, which one is watched, and what happens when it goes.</summary>
public sealed class CurtainGameWindowTests : CurtainServiceTest
{
    [Fact]
    public void A_game_that_stays_in_a_window_is_watched_too()
    {
        StartInAWindow();
        _service.Tick();
        _time.Now += CurtainService.WindowedGameGrace;

        TickTwice();

        _screen[^1].ShouldBe("hide");
        _watches.ShouldBe(["watch:Charlie:2000"]);
    }

    [Fact]
    public void Another_window_in_between_starts_the_wait_again()
    {
        StartInAWindow();
        _service.Tick();
        _time.Now += TimeSpan.FromSeconds(3);
        _env.Focus(_env.Start(400, "Discord", _start));
        _service.Tick();
        _env.Focus(_game);
        _service.Tick();
        _time.Now += TimeSpan.FromSeconds(3);

        TickTwice();

        _service.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void A_game_without_a_window_handle_is_not_watched()
    {
        StreamingWithoutCurtain();
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));
        Notice("starting");
        _env.Foreground = new ForegroundWindow(ForegroundStatus.Found, _game, 0);

        TickTwice();

        _screen[^1].ShouldBe("hide");
        _watches.ShouldBeEmpty();
    }

    [Fact]
    public void A_game_seen_for_a_moment_while_connecting_is_not_watched()
    {
        _fakes.Record(@"C:\Games\Delta");
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));
        Connect();
        _service.StreamApplied(true);
        _env.Focus(_game);
        _service.Tick();

        _env.Focus(_playnite);
        TickTwice();

        _screen[^1].ShouldBe("hide");
        _watches.ShouldBeEmpty();
    }

    [Fact]
    public void Playnite_is_never_the_game()
    {
        StreamingWithoutCurtain();
        _fakes.Search.InFolder.Add(new FoundProcess(_playnite, 1, Elevated: false));
        Notice("starting");

        TickTwice();

        _service.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void The_game_still_in_front_after_the_close_request_stays_covered()
    {
        GameInFrontAfterStart();
        _service.StreamApplied(true);
        _service.CloseStarted("Delta");

        TickTwice();

        _service.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void A_window_that_goes_after_the_close_request_is_not_news()
    {
        GameInFrontAfterStart();
        _env.Focus(_playnite);
        _service.CloseStarted("Delta");

        _windowGone!();

        _view!.Kind.ShouldBe(CurtainKind.Close);
        _log.Lines(DiagnosticEvents.CurtainGameGone).ShouldBeEmpty();
    }

    [Fact]
    public void A_window_that_goes_is_no_longer_watched_and_the_log_says_what_was_in_front()
    {
        GameInFrontAfterStart();
        _env.Focus(_playnite);

        _windowGone!();

        _watches.ShouldBe(["watch:Charlie:2000", "stop"]);
        _asked.ShouldBe(["Delta||0", "Delta||0"], "each new curtain chooses its card");
        _log.Coded.ShouldContain((DiagnosticEvents.CurtainGameGone, DiagnosticLevel.Info, "game window gone; in front: Playnite.FullscreenApp"));
    }

    [Fact]
    public void A_game_comes_back_only_with_a_window()
    {
        GameInFrontAfterStart();
        _env.Focus(_playnite);
        _windowGone!();

        _env.Foreground = new ForegroundWindow(ForegroundStatus.Found, _env.Start(201, "Charlie", _start), 0);
        TickTwice();

        _service.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void A_new_start_forgets_the_game_whose_window_went()
    {
        GameInFrontAfterStart();
        _env.Focus(_playnite);
        _windowGone!();
        Notice("starting", name: "Echo");
        Notice("stopped", name: "Echo");
        _view!.Kind.ShouldBe(CurtainKind.GameEnded);

        _env.Focus(_env.Start(201, "Charlie", _start));
        _service.Tick();

        _service.IsActive.ShouldBeTrue("it is not the game of this curtain");
    }

    [Fact]
    public void A_game_that_came_back_once_is_not_expected_again()
    {
        GameInFrontAfterStart();
        _env.Focus(_playnite);
        _windowGone!();
        GameIsBack();
        _service.IsActive.ShouldBeFalse();
        _env.Focus(_env.Start(400, "Discord", _start));
        Notice("stopped");
        _service.IsActive.ShouldBeTrue();

        GameIsBack();

        _service.IsActive.ShouldBeTrue("Playnite already said this game stopped");
    }

    // REF9b: how long the program whose window went is still expected back, before the session's record (ADR 0069) holds it.
    [Theory]
    [InlineData("Charlie")]
    [InlineData("CHARLIE")]
    public void A_game_that_restarts_is_recognized_even_after_Playnite_said_it_stopped(string program)
    {
        WindowGoes();
        Notice("stopped");

        GameIsBack(program);

        _service.IsActive.ShouldBeFalse();
        _log.Lines(DiagnosticEvents.CurtainLeft)[^1].ShouldBe("left: the game came back");
        _watches.ShouldBe(["watch:Charlie:2000", "stop", $"watch:{program}:2010"]);
    }

    [Fact]
    public void A_game_that_restarts_is_recognized_under_the_next_curtain_too()
    {
        WindowGoes();
        Notice("stopped");
        _time.Now += CurtainService.RunningScreenFade;
        TickTwice();
        _service.IsActive.ShouldBeFalse("Playnite is in front");
        StoppedWithDiscordInFront();

        GameIsBack();

        _service.IsActive.ShouldBeFalse();
        _log.Lines(DiagnosticEvents.CurtainLeft)[^1].ShouldBe("left: the game came back");
    }

    [Theory]
    [InlineData("a close request")]
    [InlineData("the end of the session")]
    [InlineData("Playnite leaving")]
    [InlineData("another stream")]
    public void Nobody_expects_the_game_back_after(string what)
    {
        WindowGoes();
        switch (what)
        {
            case "a close request":
                _service.CloseStarted("Delta");
                _service.CloseSettled(gone: false);
                break;
            case "the end of the session":
                _service.EndSessionStage(EndSessionStage.ClosingGame);
                _service.EndSessionFinished(EndSessionResult.GameStillOpen);
                break;
            case "Playnite leaving":
                Notice("stopped");
                _playniteGone!();
                _view!.Kind.ShouldBe(CurtainKind.PlayniteLeft);
                TickTwice();
                break;
            default:
                _service.StreamEnded();
                StreamingWithoutCurtain();
                break;
        }

        _service.IsActive.ShouldBeFalse();
        StoppedWithDiscordInFront();

        GameIsBack();

        _service.IsActive.ShouldBeTrue("it is one more window in front, not the game of this curtain");
    }

    [Fact]
    public void A_game_that_only_changed_windows_is_still_watched()
    {
        GameInFrontAfterStart();
        _windowGone!();
        _watches.ShouldBe(["watch:Charlie:2000"]);
        _env.Focus(_playnite);

        _windowGone!();

        _view!.Kind.ShouldBe(CurtainKind.GameEnded);
    }

    [Fact]
    public void A_cancelled_start_stops_watching_the_game_before_it()
    {
        GameInFrontAfterStart();

        Notice("cancelled");

        _watches.ShouldBe(["watch:Charlie:2000", "stop"]);
        _env.Focus(_playnite);
        _windowGone!();
        _service.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void A_Playnite_in_a_window_does_not_have_to_fill_the_screen()
    {
        _settings.Current = Settings() with { Launcher = new LauncherSettings { ProcessNames = ["Playnite.DesktopApp"] } };
        _covers = false;
        Connect();
        _env.Focus(_env.Start(102, "Playnite.DesktopApp", _start));

        TickTwice();

        _screen[^1].ShouldBe("hide");
    }

    [Fact]
    public void Without_a_launcher_in_the_settings_the_curtain_waits_for_the_full_screen_Playnite()
    {
        _settings.Current = Settings() with { Launcher = new LauncherSettings { ProcessNames = [] } };
        Connect();
        _env.Focus(_playnite);

        TickTwice();

        _screen[^1].ShouldBe("hide");
    }

    private void StartInAWindow()
    {
        StreamingWithoutCurtain();
        _covers = false;
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));
        Notice("starting");
        _env.Focus(_game);
    }

    private void WindowGoes()
    {
        GameInFrontAfterStart();
        _env.Focus(_playnite);
        _windowGone!();
        _view!.Kind.ShouldBe(CurtainKind.GameEnded);
    }

    /// <summary>One more notice, with neither Playnite nor the game in front: it brings the curtain by itself.</summary>
    private void StoppedWithDiscordInFront()
    {
        _env.Focus(_env.Start(400, "Discord", _start));
        _time.Now += TimeSpan.FromSeconds(1);
        Notice("stopped");
        _view!.Kind.ShouldBe(CurtainKind.GameEnded);
        _service.IsActive.ShouldBeTrue();
    }

    /// <summary>The same program in front again, as a new process.</summary>
    private void GameIsBack(string program = "Charlie")
    {
        _env.Focus(_env.Start(201, program, _start));
        _service.Tick();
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
}

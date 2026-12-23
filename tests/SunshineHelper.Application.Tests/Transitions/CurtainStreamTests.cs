using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>REF8: what the curtain keeps, and what it forgets, when a stream starts, is applied and ends.</summary>
public sealed class CurtainStreamTests : CurtainServiceTest
{
    [Fact]
    public void The_limits_of_the_service_are_these()
    {
        CurtainService.NoticeMaxAge.ShouldBe(TimeSpan.FromSeconds(10));
        CurtainService.ReadInterval.ShouldBe(TimeSpan.FromMilliseconds(250));
        CurtainService.WindowedGameGrace.ShouldBe(TimeSpan.FromSeconds(5));
        CurtainService.RunningScreenFade.ShouldBe(TimeSpan.FromMilliseconds(1500));
    }

    [Fact]
    public void A_new_stream_does_not_speak_of_the_game_of_the_last_one()
    {
        StreamingWithoutCurtain();
        _service.StreamApplied(true);
        Notice("starting");
        _service.StreamEnded();

        Connect();

        _view!.Device.ShouldBe("Tablet");
        _view.Profile.ShouldBe("Sofá");
        _view.Game.ShouldBeNull();
        _view.Source.ShouldBeNull();
        _view.Steps[0].State.ShouldBe(CurtainStepState.Running, "this profile is not applied yet");
    }

    // REF9a: what a pause of the stream keeps and what it forgets, before the session's record (ADR 0069) holds it.
    [Fact]
    public void After_a_pause_the_folder_Playnite_gave_still_tells_which_window_is_the_game()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _service.StreamEnded();
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));
        Connect();
        _service.StreamApplied(true);
        _env.Focus(_game);

        TickTwice();

        _screen[^1].ShouldBe("hide");
        _fakes.Search.Folders.Distinct().ShouldBe([@"C:\Games\Delta"]);
    }

    [Fact]
    public void After_a_pause_closing_the_game_still_finds_the_picture_Playnite_sent()
    {
        StreamingWithoutCurtain();
        Notice("starting", cover: "cover.png");
        _service.StreamEnded();
        StreamingWithoutCurtain();

        _service.CloseStarted("Delta");

        _asked[^1].ShouldBe("Delta|cover.png|0");
    }

    // D-CORTINA-SEM-CAPA-RETOMADA: a known defect, for CE2 to fix.
    [Fact]
    public void After_a_pause_a_game_left_by_its_own_menu_has_no_name_and_no_picture()
    {
        _found = new(CurtainCoverSource.Playnite, "copy.jpg");
        GameInFrontAfterStart();
        _service.StreamEnded();
        Connect();
        _service.StreamApplied(true);
        TickTwice();
        _asked.Clear();
        _env.Focus(_playnite);

        _windowGone!();

        _view!.Kind.ShouldBe(CurtainKind.GameEnded);
        _view.Game.ShouldBeNull();
        _view.Cover.ShouldBe(CurtainCover.Generated);
        _asked.ShouldBeEmpty();
    }

    [Fact]
    public void A_start_with_no_stream_says_nothing_about_the_game_to_the_next_one()
    {
        Notice("starting", cover: "cover.png");
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));
        Connect();
        _service.StreamApplied(true);
        _env.Focus(_game);
        TickTwice();
        _service.IsActive.ShouldBeTrue("its folder was not kept");

        _service.CloseStarted("Delta");

        _asked.ShouldBe(["Delta||0"], "nor its picture");
    }

    [Fact]
    public void A_stream_that_starts_over_another_stops_watching_both_windows()
    {
        GameInFrontAfterStart();

        Connect();

        _watches.ShouldBe(["watch:Charlie:2000", "stop"]);
        _playniteWatches.ShouldBe(["watch:Playnite.FullscreenApp:1000", "stop"]);
    }

    [Fact]
    public void A_stream_that_starts_while_another_was_ending_covers_its_own_end()
    {
        StreamingWithoutCurtain();
        _service.EndSessionStage(Application.CloseGame.EndSessionStage.ClosingPlaynite);
        StreamingWithoutCurtain();

        _service.EndSessionStage(Application.CloseGame.EndSessionStage.ClosingPlaynite);

        _screen.ShouldBe(["show"]);
    }

    [Fact]
    public void A_profile_without_the_curtain_reads_no_picture_and_watches_no_window()
    {
        Connect(new() { Show = false, Kind = CurtainCardKind.Image, ImageFile = "mine.jpg" });
        _env.Focus(_playnite);
        Notice("stopped");
        Notice("starting");

        _log.Coded.ShouldContain((DiagnosticEvents.CurtainShown, DiagnosticLevel.Info, "not shown: off for this profile"));
        _images.ShouldBeEmpty();
        _asked.ShouldBeEmpty();
        _playniteWatches.ShouldBeEmpty();
        _screen.ShouldBeEmpty();
    }

    [Fact]
    public void The_log_says_only_when_the_stream_starts_with_a_game_open()
    {
        Connect();
        _log.Lines(DiagnosticEvents.CurtainNotice).ShouldBeEmpty();

        _signal.Open = true;
        Connect();

        _log.Lines(DiagnosticEvents.CurtainNotice).ShouldBe(["the stream starts with a game open in Playnite"]);
    }

    [Fact]
    public void Applying_the_profile_redraws_only_the_curtain_of_the_connection()
    {
        StreamingWithoutCurtain();

        _service.StreamApplied(true);
        _screen.ShouldBeEmpty("the curtain already left");

        Notice("starting");
        _service.StreamApplied(true);
        _screen.ShouldBe(["show"], "it is about a game now");
    }

    [Fact]
    public void After_the_stream_a_notice_shows_nothing()
    {
        StreamingWithoutCurtain();
        _service.StreamEnded();

        Notice("starting");

        _screen.ShouldBeEmpty();
        _service.CoversEndSession.ShouldBeFalse();
        _log.Lines(DiagnosticEvents.CurtainNotice).ShouldBe(["notice: Starting (no stream)"]);
    }

    [Fact]
    public void A_game_that_stopped_before_the_stream_still_gives_its_screen_time_to_fade()
    {
        Notice("stopped");
        StreamingWithoutCurtain();
        _service.CloseStarted("Delta");

        TickTwice();
        _service.IsActive.ShouldBeTrue("the hour of the stop counts with or without a stream");

        _time.Now += CurtainService.RunningScreenFade;
        TickTwice();
        _service.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void A_cancelled_start_is_not_a_game_that_stopped()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        Notice("cancelled");
        _service.CloseStarted("Delta");

        TickTwice();

        _service.IsActive.ShouldBeFalse("no game ran: there is no screen of it to fade");
    }

    [Fact]
    public void Two_ends_in_a_row_stop_watching_once()
    {
        GameInFrontAfterStart();

        _service.StreamEnded();
        _service.StreamEnded();

        _watches.Count(call => call == "stop").ShouldBe(1);
        _playniteWatches.Count(call => call == "stop").ShouldBe(1);
    }

    [Fact]
    public void Without_a_curtain_up_a_reading_looks_at_nothing()
    {
        StreamingWithoutCurtain();
        _env.Calls.Clear();

        _service.Tick();

        _env.Calls.ShouldBeEmpty();
    }

    [Fact]
    public void Every_way_out_says_why()
    {
        _service.StreamApplied(true);
        GameInFrontAfterStart(); // The curtain of the connection, then the one of the start.
        _service.CloseStarted("Delta");
        Notice("stopped");
        _time.Now += CurtainService.RunningScreenFade;
        _env.Focus(_playnite);
        TickTwice();

        _log.Lines(DiagnosticEvents.CurtainLeft).ShouldBe(["left: the target is in front", "left: the target is in front", "left: the target is in front"]);
        _log.Lines(DiagnosticEvents.CurtainShown).ShouldBe(["shown (Connect)", "shown (Launch)", "shown (Close)"]);
    }

    [Fact]
    public void At_the_limit_the_log_does_not_give_a_window_as_the_reason()
    {
        Connect();
        _time.Now += CurtainTimings.Default.Connect;

        _service.Tick();

        _log.Lines(DiagnosticEvents.CurtainLeft).ShouldBe(["left after the limit"]);
        _log.Lines(DiagnosticEvents.CurtainTimedOut).ShouldBe(["gave up waiting (Connect); in front: none"]);
    }

    [Fact]
    public void A_question_counts_only_with_a_window()
    {
        Connect();
        _question = true;

        _service.Tick();

        _service.IsActive.ShouldBeTrue();
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void The_end_of_a_close_request_does_not_touch_the_curtain_of_a_start(bool gone, bool stillClosing)
    {
        StreamingWithoutCurtain();
        Notice("starting");

        _service.CloseSettled(gone, stillClosing);

        _screen.ShouldBe(["show"]);
        _service.IsActive.ShouldBeTrue();
    }
}

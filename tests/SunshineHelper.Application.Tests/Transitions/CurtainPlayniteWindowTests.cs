using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>REF8: Playnite's own window, watched for the person leaving by its menu (I43c).</summary>
public sealed class CurtainPlayniteWindowTests : CurtainServiceTest
{
    private const string Watched = "watch:Playnite.FullscreenApp:1000";

    [Fact]
    public void It_is_watched_only_when_the_curtain_leaves()
    {
        Connect();
        _env.Focus(_playnite);

        _service.Tick();
        _playniteWatches.ShouldBeEmpty();

        _service.Tick();
        _playniteWatches.ShouldBe([Watched]);
    }

    [Fact]
    public void Its_loading_picture_at_the_limit_is_not_watched()
    {
        Connect();
        _env.Focus(_playnite);
        _covers = false;
        _time.Now += CurtainTimings.Default.Connect;

        _service.Tick();

        _screen.ShouldBe(["show", "timeout", "hide"]);
        _playniteWatches.ShouldBeEmpty();
    }

    [Fact]
    public void The_same_window_is_watched_once_and_a_new_one_takes_its_place()
    {
        GameInFrontAfterStart();
        _env.Focus(_playnite);
        Notice("stopped");
        _playniteWatches.ShouldBe([Watched]);

        _env.Foreground = new ForegroundWindow(ForegroundStatus.Found, _playnite, 1001);
        _time.Now += TimeSpan.FromSeconds(1);
        Notice("stopped");

        _playniteWatches.ShouldBe([Watched, "stop", "watch:Playnite.FullscreenApp:1001"]);
    }

    [Fact]
    public void Without_a_window_handle_there_is_nothing_to_watch()
    {
        StreamingWithoutCurtain();
        _env.Foreground = new ForegroundWindow(ForegroundStatus.Found, _playnite, 0);

        Notice("stopped");

        _playniteWatches.ShouldBe([Watched]);
    }

    [Fact]
    public void The_same_window_that_hid_and_came_back_takes_the_curtain_away_and_is_watched_again()
    {
        WatchingPlaynite();
        PlayniteCloses();
        _playniteWatches.ShouldBe([Watched, "stop"]);
        _log.Coded.ShouldContain((DiagnosticEvents.CurtainGameGone, DiagnosticLevel.Info, "Playnite's window gone, with no game open"));

        _env.Focus(_playnite);
        TickTwice();

        _screen.ShouldBe(["show", "hide"]);
        _playniteWatches.ShouldBe([Watched, "stop", Watched]);
    }

    // D-CORTINA-FECHAR-SOZINHA: Playnite said "stopped" early, and the game of the Xbox store goes on.
    [Fact]
    public void Its_window_that_goes_with_a_game_still_watched_is_not_the_end()
    {
        GameInFrontAfterStart();
        Notice("stopped");
        int drawn = _screen.Count;

        _playniteGone!();

        _screen.Count.ShouldBe(drawn);
        _log.Lines(DiagnosticEvents.CurtainGameGone).ShouldBeEmpty();
    }

    [Fact]
    public void Its_window_that_goes_while_the_session_ends_does_not_bring_back_a_curtain_that_left()
    {
        StreamingWithoutCurtain();
        _service.EndSessionStage(EndSessionStage.ClosingPlaynite);
        _question = true;
        _service.Tick();
        _screen.ShouldBe(["show", "hide"]);

        _playniteGone!();

        _screen.ShouldBe(["show", "hide"]);
    }

    [Fact]
    public void Its_window_that_goes_after_an_ending_that_stopped_is_covered()
    {
        StreamingWithoutCurtain();
        _service.EndSessionStage(EndSessionStage.ClosingPlaynite);
        _service.EndSessionFinished(EndSessionResult.PlayniteStillOpen);

        _playniteGone!();

        _screen.ShouldBe(["show", "hide", "show"]);
        _view!.Kind.ShouldBe(CurtainKind.PlayniteLeft);
    }

    [Fact]
    public void Its_window_that_goes_after_the_stream_covers_nothing()
    {
        StreamingWithoutCurtain();
        _service.StreamEnded();

        _playniteGone!();

        _screen.ShouldBeEmpty();
    }

    [Fact]
    public void After_closing_a_game_a_new_window_of_Playnite_is_as_good_as_the_old_one()
    {
        GameInFrontAfterStart();
        _service.CloseStarted("Delta");
        Notice("stopped");
        _time.Now += CurtainService.RunningScreenFade;
        _env.Foreground = new ForegroundWindow(ForegroundStatus.Found, _playnite, 1001);

        TickTwice();

        _service.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void A_store_in_the_way_while_Playnite_leaves_is_minimized_without_asking_Playnite_back()
    {
        WatchingPlaynite();
        PlayniteCloses();
        _env.Calls.Clear();
        _env.Focus(_env.Start(300, "steam", _start));

        _service.Tick();

        _minimized.ShouldBe(1);
        _env.Calls.ShouldNotContain("front:Playnite.FullscreenApp");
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
}

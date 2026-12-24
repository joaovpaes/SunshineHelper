using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>The curtain of "End session", alone and next to the others (I43b, ADR 0068).</summary>
public sealed class CurtainEndSessionTests : CurtainServiceTest
{
    [Fact]
    public void Only_the_curtains_that_lead_out_of_the_stream_end_the_session()
    {
        Connect();
        _service.EndsSession.ShouldBeFalse();

        _service.EndSessionStage(EndSessionStage.ClosingPlaynite);
        _service.EndsSession.ShouldBeTrue();
    }

    [Fact]
    public void Ending_the_session_stops_watching_the_game_and_the_game_in_front_is_not_the_end()
    {
        GameInFrontAfterStart();

        _service.EndSessionStage(EndSessionStage.ClosingGame);
        TickTwice();

        _watches.ShouldBe(["watch:Charlie:2000", "stop"]);
        _service.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void After_an_ending_that_stopped_the_next_one_is_covered_again()
    {
        StreamingWithoutCurtain();
        _service.EndSessionStage(EndSessionStage.ClosingGame);
        _service.EndSessionFinished(EndSessionResult.GameStillOpen);

        _service.EndSessionStage(EndSessionStage.ClosingPlaynite);

        _screen.ShouldBe(["show", "hide", "show"]);
        Steps().ShouldBe(["ClosingPlaynite:Running", "EndingStream:Pending"]);
    }

    [Fact]
    public void The_curtain_of_a_start_that_came_meanwhile_is_left_alone()
    {
        StreamingWithoutCurtain();
        _service.EndSessionStage(EndSessionStage.ClosingGame);
        _question = true;
        _service.Tick();
        _question = false;
        Notice("starting");
        _screen.Clear();

        _service.EndSessionStage(EndSessionStage.ClosingPlaynite);
        _service.EndSessionFinished(EndSessionResult.PlayniteStillOpen);

        _screen.ShouldBeEmpty();
        _view!.Kind.ShouldBe(CurtainKind.Launch);
        _service.IsActive.ShouldBeTrue();
    }

    // I43b (ADR 0068): one curtain from the A to the end of the stream.
    [Fact]
    public void Ending_the_session_keeps_one_curtain_until_after_the_stream_ends()
    {
        StreamingWithoutCurtain();
        _env.Focus(_game);

        CoversEndSession.ShouldBeTrue();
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
    [InlineData(EndSessionResult.GameKept)]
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
        CoversEndSession.ShouldBeFalse();
        _service.EndSessionStage(EndSessionStage.ClosingPlaynite);

        Connect(new() { Show = false });
        CoversEndSession.ShouldBeFalse();
        _service.EndSessionStage(EndSessionStage.ClosingPlaynite);

        _screen.ShouldBeEmpty();
    }
}

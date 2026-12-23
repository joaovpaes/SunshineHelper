using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>REF8: the curtain of "End session" next to the others (I43b, ADR 0068).</summary>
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
}

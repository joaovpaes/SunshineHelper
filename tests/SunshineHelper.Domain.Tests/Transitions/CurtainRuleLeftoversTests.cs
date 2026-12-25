using Shouldly;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Domain.Tests.Transitions;

/// <summary>CE3b: the curtain of an ending session asks about what keeps the stream open, and only says it is over when it is
/// (addendum CE3 of docs/adr/0068-encerrar-sessao-pelo-overlay.md).</summary>
public sealed class CurtainRuleLeftoversTests : CurtainRuleTest
{
    private static readonly CurtainTimings _on = CurtainTimings.Default with { StreamStays = CurtainTimings.StreamStaysFor };
    private static readonly DateTimeOffset _at = _t0.AddSeconds(20);
    private static readonly LiveGameQuestion _question = new(GameQuestion.HoldsStream, _at.AddSeconds(30));

    private static CurtainState Reached(EndSessionStage stage, CurtainState? state = null, CurtainTimings? timings = null) =>
        CurtainRule.EndingReached(state ?? Open(CurtainKind.EndSession), stage, _at, timings ?? _on);

    private static CurtainStep At(CurtainState state, double seconds, CurtainFront front = CurtainFront.Other, CurtainTimings? timings = null) =>
        CurtainRule.Tick(state, front, _at.AddSeconds(seconds), timings ?? _on);

    private static CurtainState Asking() => CurtainRule.AskAboutGame(Reached(EndSessionStage.ClosingLeftovers), _question, _at, _on).State;

    private static CurtainState NotOver() => At(Reached(EndSessionStage.EndingStream), 15).State;

    [Fact]
    public void The_stream_has_15_seconds_to_end() => CurtainTimings.StreamStaysFor.ShouldBe(TimeSpan.FromSeconds(15));

    // The stages together can last longer than the 90 s that were enough for the game and Playnite.
    [Theory]
    [InlineData(EndSessionStage.ClosingPlaynite)]
    [InlineData(EndSessionStage.ClosingLeftovers)]
    [InlineData(EndSessionStage.EndingStream)]
    public void Every_stage_has_the_whole_limit(EndSessionStage stage) => Reached(stage).Deadline.ShouldBe(_at + _on.EndSession);

    [Fact]
    public void A_stream_that_does_not_end_is_told_after_15_seconds_and_only_once()
    {
        CurtainState state = Reached(EndSessionStage.EndingStream);

        At(state, 14.75).ShouldBe(new CurtainStep(state, CurtainActions.None));
        CurtainStep step = At(state, 15);

        step.ShouldBe(new CurtainStep(state with { Exit = true }, CurtainActions.ShowAttention));
        At(step.State, 15.25).ShouldBe(new CurtainStep(step.State, CurtainActions.None));
    }

    // With both switches on, this one still decides about this curtain.
    [Fact]
    public void Only_the_last_stage_says_the_stream_did_not_end()
    {
        At(Reached(EndSessionStage.ClosingPlaynite), 60).Actions.ShouldBe(CurtainActions.None);
        At(Reached(EndSessionStage.ClosingLeftovers), 60, timings: CurtainTimings.WithExit with { StreamStays = _on.StreamStays }).Actions.ShouldBe(CurtainActions.None);
    }

    [Fact]
    public void B_shows_the_screen() =>
        CurtainRule.TakeExit(NotOver(), _at.AddSeconds(20), _on).ShouldBe(new CurtainStep(CurtainState.Hidden, CurtainActions.Hide));

    [Fact]
    public void Nobody_there_the_curtain_still_leaves_at_its_limit() =>
        At(NotOver(), 90).ShouldBe(new CurtainStep(CurtainState.Hidden, CurtainActions.Hide | CurtainActions.NoticeTimeout));

    [Fact]
    public void A_stream_that_ends_after_that_takes_the_curtain_as_always()
    {
        CurtainState over = CurtainRule.StreamEnded(NotOver(), _at.AddSeconds(16), _on).State;

        At(over, 17).Actions.ShouldBe(CurtainActions.None);
        At(over, 18).Actions.ShouldBe(CurtainActions.Hide);
    }

    [Fact]
    public void With_the_switch_off_the_stages_change_nothing()
    {
        CurtainState state = Open(CurtainKind.EndSession);

        Reached(EndSessionStage.EndingStream, state, _timings).ShouldBe(state);
        Reached(EndSessionStage.EndingStream, state, CurtainTimings.WithExit).ShouldBe(state);
        At(Reached(EndSessionStage.EndingStream), 40, timings: _timings).Actions.ShouldBe(CurtainActions.None);
    }

    [Theory]
    [InlineData(CurtainKind.PlayniteLeft)]
    [InlineData(CurtainKind.Launch)]
    public void The_stages_are_only_about_their_own_curtain(CurtainKind kind) =>
        Reached(EndSessionStage.EndingStream, Open(kind)).ShouldBe(Open(kind));

    [Fact]
    public void A_curtain_that_left_or_whose_stream_is_over_learns_no_stage()
    {
        CurtainState over = CurtainRule.StreamEnded(Open(CurtainKind.EndSession), _at, _on).State;

        Reached(EndSessionStage.EndingStream, CurtainState.Hidden).ShouldBe(CurtainState.Hidden);
        Reached(EndSessionStage.EndingStream, over).ShouldBe(over);
    }

    [Fact]
    public void The_question_shows_with_the_time_to_answer()
    {
        CurtainStep step = CurtainRule.AskAboutGame(Reached(EndSessionStage.ClosingLeftovers), _question, _at, _on);

        step.Actions.ShouldBe(CurtainActions.ShowAttention);
        step.State.ShouldBe(Reached(EndSessionStage.ClosingLeftovers) with
        {
            Phase = CurtainPhase.Attention,
            AboutGame = GameQuestion.HoldsStream,
            Deadline = _question.Until,
        });
    }

    // One of the programs closed by itself: the curtain draws the name of the other.
    [Fact]
    public void The_same_stage_again_does_not_give_more_time_to_answer() =>
        CurtainRule.EndingReached(Asking(), EndSessionStage.ClosingLeftovers, _at.AddSeconds(5), _on).ShouldBe(Asking());

    // The app let go before the curtain read that nobody is asked any more.
    [Fact]
    public void The_last_stage_counts_even_with_the_question_still_on_screen()
    {
        CurtainState last = CurtainRule.EndingReached(Asking(), EndSessionStage.EndingStream, _at.AddSeconds(30), _on);

        CurtainState alone = At(last, 30.25).State;

        (alone.AboutGame, alone.Exit).ShouldBe((null, false));
        alone.Deadline.ShouldBe(_at.AddSeconds(30.25) + _on.EndSession);
        At(alone, 44.75).Actions.ShouldBe(CurtainActions.None);
        At(alone, 45).State.Exit.ShouldBeTrue();
    }

    [Theory]
    [InlineData(CurtainKind.Close)]
    [InlineData(CurtainKind.GameEnded)]
    [InlineData(CurtainKind.PlayniteLeft)]
    public void No_other_curtain_asks_about_it(CurtainKind kind) =>
        CurtainRule.AskAboutGame(Open(kind), _question, _at, _on).Actions.ShouldBe(CurtainActions.None);

    [Fact]
    public void Ending_it_keeps_the_curtain_with_its_whole_limit() =>
        CurtainRule.AnswerAboutGame(Asking(), end: true, _at.AddSeconds(5), _on)
            .ShouldBe(new CurtainStep(Reached(EndSessionStage.ClosingLeftovers) with { Deadline = _at.AddSeconds(5) + _on.EndSession }, CurtainActions.HideAttention));

    [Fact]
    public void Seeing_the_screen_takes_the_curtain_away_and_brings_the_program() =>
        CurtainRule.AnswerAboutGame(Asking(), end: false, _at.AddSeconds(5), _on)
            .ShouldBe(new CurtainStep(CurtainState.Hidden, CurtainActions.HideAttention | CurtainActions.Hide | CurtainActions.ShowGame));

    // Nobody is ended without an answer, and the curtain goes on to say that the stream did not end.
    [Fact]
    public void Without_an_answer_the_curtain_stays_and_does_not_ask_again()
    {
        CurtainStep step = At(Asking(), 30);

        step.Actions.ShouldBe(CurtainActions.HideAttention);
        (step.State.Phase, step.State.AboutGame).ShouldBe((CurtainPhase.Covering, null));
        CurtainRule.AskAboutGame(step.State, _question, _at.AddSeconds(30.25), _on).ShouldBe(new CurtainStep(step.State, CurtainActions.None));
    }

    // The person left by Moonlight with the question on screen.
    [Fact]
    public void A_stream_that_ends_during_the_question_does_not_get_a_new_limit()
    {
        CurtainState over = CurtainRule.StreamEnded(Asking(), _at.AddSeconds(5), _on).State;
        CurtainStep step = CurtainRule.AskAboutGame(over, null, _at.AddSeconds(6), _on);

        step.State.Deadline.ShouldBe(_at.AddSeconds(5) + _on.EndTail);
        At(step.State, 7).Actions.ShouldBe(CurtainActions.Hide);
        CurtainRule.AskAboutGame(CurtainRule.StreamEnded(Reached(EndSessionStage.ClosingLeftovers), _at, _on).State, _question, _at, _on).Actions
            .ShouldBe(CurtainActions.None);
    }
}

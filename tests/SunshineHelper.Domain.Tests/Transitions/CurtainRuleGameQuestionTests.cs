using Shouldly;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Domain.Tests.Transitions;

/// <summary>The curtain that asks about a game that was asked to close and still has its window (CE1b, addendum 14 of
/// docs/adr/0016-fechar-jogo-pelo-controle.md).</summary>
public sealed class CurtainRuleGameQuestionTests : CurtainRuleTest
{
    private static readonly DateTimeOffset _at = _t0.AddSeconds(16);

    private static CurtainState Closing() => CurtainRule.Linger(Open(CurtainKind.Close), _timings);

    private static CurtainState Asking() => CurtainRule.AskAboutGame(Closing(), asking: true, _at).State;

    private static CurtainState AskingAboutStore()
    {
        CurtainState state = Closing();
        for (int second = 1; state.Phase != CurtainPhase.Attention; second++)
        {
            state = CurtainRule.Tick(state, CurtainFront.KnownLauncher, _t0.AddSeconds(second), _timings).State;
        }

        return state;
    }

    [Fact]
    public void The_question_shows_on_the_curtain_that_covers_the_closing()
    {
        CurtainStep step = CurtainRule.AskAboutGame(Closing(), asking: true, _at);

        step.Actions.ShouldBe(CurtainActions.ShowAttention);
        step.State.ShouldBe(Closing() with { Phase = CurtainPhase.Attention, AboutGame = true });
    }

    [Fact]
    public void Asked_once_it_is_not_drawn_again() =>
        CurtainRule.AskAboutGame(Asking(), asking: true, _at.AddSeconds(1)).ShouldBe(new CurtainStep(Asking(), CurtainActions.None));

    [Theory]
    [InlineData(CurtainKind.Connect)]
    [InlineData(CurtainKind.Launch)]
    [InlineData(CurtainKind.GameEnded)]
    [InlineData(CurtainKind.BackToPlaynite)]
    [InlineData(CurtainKind.EndSession)]
    [InlineData(CurtainKind.PlayniteLeft)]
    public void Any_other_curtain_does_not_ask(CurtainKind kind) =>
        CurtainRule.AskAboutGame(Open(kind), asking: true, _at).ShouldBe(new CurtainStep(Open(kind), CurtainActions.None));

    [Fact]
    public void A_hidden_curtain_does_not_come_back_to_ask() =>
        CurtainRule.AskAboutGame(CurtainState.Hidden, asking: true, _at).ShouldBe(new CurtainStep(CurtainState.Hidden, CurtainActions.None));

    [Fact]
    public void A_game_that_left_is_not_asked_about()
    {
        CurtainState left = CurtainRule.GameLeft(Closing(), _at, _timings).State;

        CurtainRule.AskAboutGame(left, asking: true, _at).ShouldBe(new CurtainStep(left, CurtainActions.None));
    }

    [Fact]
    public void It_takes_the_place_of_the_question_about_a_store()
    {
        CurtainStep step = CurtainRule.AskAboutGame(AskingAboutStore(), asking: true, _at);

        step.Actions.ShouldBe(CurtainActions.ShowAttention);
        step.State.AboutGame.ShouldBeTrue();
    }

    [Fact]
    public void A_curtain_pulled_back_for_a_store_asks_only_when_it_is_back()
    {
        CurtainState retracted = CurtainRule.PressA(AskingAboutStore(), _t0.AddSeconds(10)).State;

        CurtainRule.AskAboutGame(retracted, asking: true, _at).ShouldBe(new CurtainStep(retracted, CurtainActions.None));
    }

    [Theory]
    [InlineData(CurtainFront.Other)]
    [InlineData(CurtainFront.NotInTheWay)]
    [InlineData(CurtainFront.KnownLauncher)]
    [InlineData(CurtainFront.WaitingLauncher)]
    public void The_question_stays_whatever_is_in_front(CurtainFront front) =>
        CurtainRule.Tick(Asking(), front, _at.AddSeconds(5), _timings).ShouldBe(new CurtainStep(Asking(), CurtainActions.None));

    [Fact]
    public void A_window_that_asks_something_still_takes_the_curtain_away() =>
        CurtainRule.Tick(Asking(), CurtainFront.Question, _at, _timings)
            .ShouldBe(new CurtainStep(CurtainState.Hidden, CurtainActions.HideAttention | CurtainActions.Hide));

    [Fact]
    public void With_nothing_to_ask_any_more_the_curtain_goes_on_waiting()
    {
        CurtainStep step = CurtainRule.AskAboutGame(Asking(), asking: false, _at.AddSeconds(4));

        step.Actions.ShouldBe(CurtainActions.HideAttention);
        step.State.ShouldBe(Closing());
    }

    [Fact]
    public void The_question_about_a_store_does_not_leave_with_the_game() =>
        CurtainRule.AskAboutGame(AskingAboutStore(), asking: false, _at).ShouldBe(new CurtainStep(AskingAboutStore(), CurtainActions.None));

    [Fact]
    public void Ending_the_game_keeps_the_curtain_until_Playnite_is_back()
    {
        CurtainStep step = CurtainRule.AnswerAboutGame(Asking(), end: true);

        step.Actions.ShouldBe(CurtainActions.HideAttention);
        step.State.ShouldBe(Closing());
    }

    [Fact]
    public void Seeing_the_game_takes_the_curtain_away_and_brings_the_game() =>
        CurtainRule.AnswerAboutGame(Asking(), end: false)
            .ShouldBe(new CurtainStep(CurtainState.Hidden, CurtainActions.HideAttention | CurtainActions.Hide | CurtainActions.ShowGame));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_answer_with_no_question_about_the_game_changes_nothing(bool end)
    {
        CurtainRule.AnswerAboutGame(Closing(), end).ShouldBe(new CurtainStep(Closing(), CurtainActions.None));
        CurtainRule.AnswerAboutGame(AskingAboutStore(), end).ShouldBe(new CurtainStep(AskingAboutStore(), CurtainActions.None));
    }

    // Nobody answered: the game is shown, and "the curtain took too long" would be a lie.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Without_an_answer_the_game_is_shown_at_the_limit(bool stillAsking)
    {
        CurtainState state = CurtainRule.AskAboutGame(Asking(), stillAsking, Asking().Deadline).State;

        CurtainRule.Tick(state, CurtainFront.Other, state.Deadline, _timings)
            .ShouldBe(new CurtainStep(CurtainState.Hidden, CurtainActions.HideAttention | CurtainActions.Hide | CurtainActions.ShowGame));
    }

    [Fact]
    public void The_limit_is_45_seconds_after_the_request() => Asking().Deadline.ShouldBe(_t0.AddSeconds(45));
}

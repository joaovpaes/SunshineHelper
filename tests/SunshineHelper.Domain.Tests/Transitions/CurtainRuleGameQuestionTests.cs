using Shouldly;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Domain.Tests.Transitions;

/// <summary>The curtain that asks about a game that does not leave (CE1b and CE1c, addendum 14 of
/// docs/adr/0016-fechar-jogo-pelo-controle.md).</summary>
public sealed class CurtainRuleGameQuestionTests : CurtainRuleTest
{
    private static readonly DateTimeOffset _at = _t0.AddSeconds(16);

    private static readonly LiveGameQuestion _stillOpen = new(GameQuestion.StillOpen, _t0.AddSeconds(45));
    private static readonly LiveGameQuestion _stuck = new(GameQuestion.Stuck, _t0.AddSeconds(76));

    private static CurtainStep Ask(CurtainState state, LiveGameQuestion? question, DateTimeOffset at) => CurtainRule.AskAboutGame(state, question, at, _timings);

    private static CurtainStep Answer(CurtainState state, bool end) => CurtainRule.AnswerAboutGame(state, end, _at, _timings);

    private static CurtainState Closing() => CurtainRule.Linger(Open(CurtainKind.Close), _timings);

    private static CurtainState Asking() => Ask(Closing(), _stillOpen, _at).State;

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
        CurtainStep step = Ask(Closing(), _stillOpen, _at);

        step.Actions.ShouldBe(CurtainActions.ShowAttention);
        step.State.ShouldBe(Closing() with { Phase = CurtainPhase.Attention, AboutGame = GameQuestion.StillOpen });
    }

    [Fact]
    public void Asked_once_it_is_not_drawn_again() =>
        Ask(Asking(), _stillOpen, _at.AddSeconds(1)).ShouldBe(new CurtainStep(Asking(), CurtainActions.None));

    [Theory]
    [InlineData(CurtainKind.Connect)]
    [InlineData(CurtainKind.Launch)]
    [InlineData(CurtainKind.GameEnded)]
    [InlineData(CurtainKind.BackToPlaynite)]
    [InlineData(CurtainKind.PlayniteLeft)]
    public void Any_other_curtain_does_not_ask(CurtainKind kind) =>
        Ask(Open(kind), _stillOpen, _at).ShouldBe(new CurtainStep(Open(kind), CurtainActions.None));

    [Fact]
    public void A_hidden_curtain_does_not_come_back_to_ask() =>
        Ask(CurtainState.Hidden, _stillOpen, _at).ShouldBe(new CurtainStep(CurtainState.Hidden, CurtainActions.None));

    [Fact]
    public void A_game_that_left_is_not_asked_about()
    {
        CurtainState left = CurtainRule.GameLeft(Closing(), _at, _timings).State;

        Ask(left, _stillOpen, _at).ShouldBe(new CurtainStep(left, CurtainActions.None));
    }

    [Fact]
    public void It_takes_the_place_of_the_question_about_a_store()
    {
        CurtainStep step = Ask(AskingAboutStore(), _stillOpen, _at);

        step.Actions.ShouldBe(CurtainActions.ShowAttention);
        step.State.AboutGame.ShouldBe(GameQuestion.StillOpen);
    }

    [Fact]
    public void A_curtain_pulled_back_for_a_store_asks_only_when_it_is_back()
    {
        CurtainState retracted = CurtainRule.PressA(AskingAboutStore(), _t0.AddSeconds(10)).State;

        Ask(retracted, _stillOpen, _at).ShouldBe(new CurtainStep(retracted, CurtainActions.None));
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
        CurtainStep step = Ask(Asking(), null, _at.AddSeconds(4));

        step.Actions.ShouldBe(CurtainActions.HideAttention);
        step.State.ShouldBe(Closing());
    }

    [Fact]
    public void The_question_about_a_store_does_not_leave_with_the_game() =>
        Ask(AskingAboutStore(), null, _at).ShouldBe(new CurtainStep(AskingAboutStore(), CurtainActions.None));

    [Fact]
    public void Ending_the_game_keeps_the_curtain_until_Playnite_is_back()
    {
        CurtainStep step = Answer(Asking(), end: true);

        step.Actions.ShouldBe(CurtainActions.HideAttention);
        step.State.ShouldBe(Closing());
    }

    [Fact]
    public void Seeing_the_game_takes_the_curtain_away_and_brings_the_game() =>
        Answer(Asking(), end: false)
            .ShouldBe(new CurtainStep(CurtainState.Hidden, CurtainActions.HideAttention | CurtainActions.Hide | CurtainActions.ShowGame));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_answer_with_no_question_about_the_game_changes_nothing(bool end)
    {
        Answer(Closing(), end).ShouldBe(new CurtainStep(Closing(), CurtainActions.None));
        Answer(AskingAboutStore(), end).ShouldBe(new CurtainStep(AskingAboutStore(), CurtainActions.None));
    }

    // Nobody answered: the game is shown, and "the curtain took too long" would be a lie.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Without_an_answer_the_game_is_shown_at_the_limit(bool stillAsking)
    {
        CurtainState state = Ask(Asking(), stillAsking ? _stillOpen : null, Asking().Deadline).State;

        CurtainRule.Tick(state, CurtainFront.Other, state.Deadline, _timings)
            .ShouldBe(new CurtainStep(CurtainState.Hidden, CurtainActions.HideAttention | CurtainActions.Hide | CurtainActions.ShowGame));
    }

    [Fact]
    public void The_limit_is_45_seconds_after_the_request() => Asking().Deadline.ShouldBe(_t0.AddSeconds(45));

    // CE1c, "End session": the curtain has a longer limit of its own, for all the stages.
    [Fact]
    public void Ending_the_session_asks_until_45_seconds_after_the_request()
    {
        CurtainStep step = Ask(Open(CurtainKind.EndSession), _stillOpen, _at);

        step.Actions.ShouldBe(CurtainActions.ShowAttention);
        step.State.ShouldBe(Open(CurtainKind.EndSession) with { Phase = CurtainPhase.Attention, AboutGame = GameQuestion.StillOpen, Deadline = _t0.AddSeconds(45) });
    }

    [Fact]
    public void After_the_question_the_rest_of_the_session_has_its_whole_time()
    {
        CurtainState asking = Ask(Open(CurtainKind.EndSession), _stillOpen, _at).State;
        CurtainState goesOn = Open(CurtainKind.EndSession) with { Deadline = _at + _timings.EndSession };

        Answer(asking, end: true).ShouldBe(new CurtainStep(goesOn, CurtainActions.HideAttention));
        Ask(asking, null, _at).ShouldBe(new CurtainStep(goesOn, CurtainActions.HideAttention));
    }

    [Fact]
    public void Seeing_the_game_takes_the_curtain_of_the_ending_session_away() =>
        Answer(Ask(Open(CurtainKind.EndSession), _stillOpen, _at).State, end: false)
            .ShouldBe(new CurtainStep(CurtainState.Hidden, CurtainActions.HideAttention | CurtainActions.Hide | CurtainActions.ShowGame));

    // CE1c, the person left by the game's own menu.
    private static CurtainState AskingAboutStuck() => Ask(Open(CurtainKind.GameEnded), _stuck, _t0.AddSeconds(46)).State;

    [Fact]
    public void The_curtain_of_a_game_left_by_its_menu_waits_for_the_question_past_its_limit()
    {
        CurtainState waiting = CurtainRule.GameEnds(Open(CurtainKind.GameEnded), _t0.AddSeconds(45));

        CurtainRule.Tick(waiting, CurtainFront.NotInTheWay, _t0.AddSeconds(47), _timings).State.Phase.ShouldBe(CurtainPhase.Covering);
        AskingAboutStuck().ShouldBe(Open(CurtainKind.GameEnded) with { Phase = CurtainPhase.Attention, AboutGame = GameQuestion.Stuck, Deadline = _t0.AddSeconds(76) });
        CurtainRule.Tick(AskingAboutStuck(), CurtainFront.NotInTheWay, _t0.AddSeconds(75), _timings).State.ShouldBe(AskingAboutStuck());
    }

    [Theory]
    [InlineData(CurtainKind.Close)]
    [InlineData(CurtainKind.EndSession)]
    [InlineData(CurtainKind.Launch)]
    public void A_stuck_game_is_only_asked_about_on_its_own_curtain(CurtainKind kind) =>
        Ask(Open(kind), _stuck, _at).ShouldBe(new CurtainStep(Open(kind), CurtainActions.None));

    [Fact]
    public void Ending_the_stuck_game_goes_back_to_Playnite_with_the_usual_limit()
    {
        CurtainStep step = Answer(AskingAboutStuck(), end: true);

        step.Actions.ShouldBe(CurtainActions.HideAttention);
        step.State.Deadline.ShouldBe(_at + _timings.BackToPlaynite);
        CurtainRule.Tick(step.State, CurtainFront.Other, _at.AddSeconds(1), _timings).Actions.ShouldBe(CurtainActions.FocusPlaynite);
    }

    // It has no window to show.
    [Fact]
    public void Leaving_the_stuck_game_open_shows_Playnite()
    {
        var leaves = new CurtainStep(CurtainState.Hidden, CurtainActions.HideAttention | CurtainActions.Hide | CurtainActions.FocusPlaynite);

        Answer(AskingAboutStuck(), end: false).ShouldBe(leaves);
        CurtainRule.Tick(AskingAboutStuck(), CurtainFront.NotInTheWay, _t0.AddSeconds(76), _timings).ShouldBe(leaves);
    }

    [Fact]
    public void A_stuck_game_that_left_during_the_question_goes_back_to_Playnite() =>
        Ask(AskingAboutStuck(), null, _t0.AddSeconds(50)).State.ShouldBe(Open(CurtainKind.GameEnded) with { Deadline = _t0.AddSeconds(50) + _timings.BackToPlaynite });
}

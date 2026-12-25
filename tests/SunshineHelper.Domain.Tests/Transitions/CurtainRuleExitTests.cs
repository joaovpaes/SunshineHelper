using Shouldly;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Domain.Tests.Transitions;

/// <summary>CE2: the way out written on the curtain, on B (addendum of docs/adr/0034-transicoes-sem-windows.md).</summary>
public sealed class CurtainRuleExitTests : CurtainRuleTest
{
    private static readonly CurtainTimings _on = CurtainTimings.WithExit;

    private static CurtainState Opened(CurtainKind kind) => CurtainRule.Open(CurtainState.Hidden, kind, _t0, _on).State;

    private static CurtainStep At(CurtainState state, double seconds, CurtainFront front = CurtainFront.Other) =>
        CurtainRule.Tick(state, front, _t0.AddSeconds(seconds), _on);

    /// <summary>A close request that lasts longer than the polite round.</summary>
    private static CurtainState Closing() => CurtainRule.Linger(Opened(CurtainKind.Close), _on);

    private static CurtainState WithExit(CurtainKind kind = CurtainKind.Launch) => kind == CurtainKind.Close ? At(Closing(), 18).State : At(Opened(kind), 15).State;

    [Theory]
    [InlineData(CurtainKind.Connect)]
    [InlineData(CurtainKind.Launch)]
    [InlineData(CurtainKind.GameEnded)]
    public void The_way_out_shows_up_after_15_seconds_and_only_once(CurtainKind kind)
    {
        CurtainState state = Opened(kind);

        At(state, 14.75).ShouldBe(new CurtainStep(state, CurtainActions.None));
        CurtainStep step = At(state, 15);

        step.Actions.ShouldBe(CurtainActions.ShowAttention);
        step.State.ShouldBe(state with { Exit = true });
        At(step.State, 15.25).ShouldBe(new CurtainStep(step.State, CurtainActions.None));
    }

    // The question about a game that does not close comes up to 2 s after its 15 s (CE1): one bar must not flash before the other.
    [Fact]
    public void Closing_a_game_waits_for_the_question_about_it_before_the_way_out()
    {
        CurtainState state = Closing();

        At(state, 17.75).Actions.ShouldBe(CurtainActions.None);
        At(state, 18).Actions.ShouldBe(CurtainActions.ShowAttention);
    }

    [Theory]
    [InlineData(CurtainKind.EndSession)]
    [InlineData(CurtainKind.PlayniteLeft)]
    [InlineData(CurtainKind.BackToPlaynite)]
    public void The_curtains_that_have_their_own_end_offer_no_way_out(CurtainKind kind)
    {
        CurtainState state = Opened(kind) with { Deadline = _t0.AddMinutes(5) };

        At(state, 100).Actions.ShouldBe(CurtainActions.None);
    }

    [Theory]
    [InlineData(CurtainKind.Connect)]
    [InlineData(CurtainKind.Launch)]
    [InlineData(CurtainKind.Close)]
    [InlineData(CurtainKind.GameEnded)]
    public void With_the_switch_off_no_way_out_shows_up(CurtainKind kind)
    {
        CurtainState state = Open(kind) with { Deadline = _t0.AddMinutes(5) };

        CurtainRule.Tick(state, CurtainFront.Other, _t0.AddSeconds(50), _timings).Actions.ShouldBe(CurtainActions.None);
    }

    [Fact]
    public void A_switch_turned_off_before_the_way_out_shows_up_keeps_it_away()
    {
        CurtainRule.Tick(Opened(CurtainKind.Launch), CurtainFront.Other, _t0.AddSeconds(30), _timings).Actions.ShouldBe(CurtainActions.None);
    }

    [Theory]
    [InlineData(CurtainKind.Launch)]
    [InlineData(CurtainKind.Close)]
    [InlineData(CurtainKind.GameEnded)]
    public void B_goes_back_to_Playnite_with_the_curtain_up_until_it_is_there(CurtainKind kind)
    {
        CurtainStep step = CurtainRule.TakeExit(WithExit(kind), _t0.AddSeconds(20), _on);

        step.Actions.ShouldBe(CurtainActions.FocusPlaynite | CurtainActions.UpdateContent);
        (step.State.Phase, step.State.Kind, step.State.Exit).ShouldBe((CurtainPhase.Covering, CurtainKind.BackToPlaynite, false));
        step.State.Deadline.ShouldBe(_t0.AddSeconds(20) + _on.BackToPlaynite);
    }

    [Fact]
    public void Playnite_is_asked_again_while_another_window_keeps_the_front()
    {
        CurtainState back = CurtainRule.TakeExit(WithExit(), _t0.AddSeconds(20), _on).State;

        At(back, 20.75).Actions.ShouldBe(CurtainActions.None);
        At(back, 21).Actions.ShouldBe(CurtainActions.FocusPlaynite);
    }

    [Fact]
    public void B_while_connecting_shows_the_screen()
    {
        CurtainStep step = CurtainRule.TakeExit(WithExit(CurtainKind.Connect), _t0.AddSeconds(20), _on);

        step.ShouldBe(new CurtainStep(CurtainState.Hidden, CurtainActions.Hide));
    }

    [Fact]
    public void Without_the_way_out_on_screen_B_does_nothing()
    {
        CurtainState state = Opened(CurtainKind.Launch);

        CurtainRule.TakeExit(state, _t0.AddSeconds(3), _on).ShouldBe(new CurtainStep(state, CurtainActions.None));
    }

    [Theory]
    [InlineData(CurtainKind.Connect, CurtainExit.SeeScreen)]
    [InlineData(CurtainKind.Launch, CurtainExit.BackToPlaynite)]
    [InlineData(CurtainKind.Close, CurtainExit.BackToPlaynite)]
    [InlineData(CurtainKind.GameEnded, CurtainExit.BackToPlaynite)]
    [InlineData(CurtainKind.BackToPlaynite, CurtainExit.BackToPlaynite)]
    [InlineData(CurtainKind.EndSession, CurtainExit.SeeScreen)]
    [InlineData(CurtainKind.PlayniteLeft, null)]
    public void Each_curtain_knows_where_its_way_out_leads(CurtainKind kind, CurtainExit? exit) => CurtainRule.ExitOf(kind).ShouldBe(exit);

    [Fact]
    public void The_game_that_shows_up_takes_the_curtain_and_the_way_out()
    {
        CurtainState state = At(WithExit(), 16, CurtainFront.Target).State;

        At(state, 16.25, CurtainFront.Target).ShouldBe(new CurtainStep(CurtainState.Hidden, CurtainActions.Hide));
    }

    [Fact]
    public void The_limit_still_ends_the_wait_with_the_way_out_on_screen()
    {
        CurtainStep step = At(WithExit(), 60);

        step.State.Kind.ShouldBe(CurtainKind.BackToPlaynite);
        step.State.Exit.ShouldBeFalse();
        step.Actions.ShouldBe(CurtainActions.FocusPlaynite | CurtainActions.NoticeTimeout | CurtainActions.UpdateContent);
    }

    [Fact]
    public void Another_transition_starts_without_the_way_out_and_counts_again()
    {
        CurtainState state = CurtainRule.Open(WithExit(), CurtainKind.GameEnded, _t0.AddSeconds(20), _on).State;

        state.Exit.ShouldBeFalse();
        At(state, 34.75).Actions.ShouldBe(CurtainActions.None);
        At(state, 35).Actions.ShouldBe(CurtainActions.ShowAttention);
    }

    // The store.
    [Fact]
    public void A_store_that_comes_to_the_front_is_still_minimized_with_the_way_out_on_screen()
    {
        CurtainStep step = At(WithExit(), 16, CurtainFront.KnownLauncher);

        step.Actions.ShouldBe(CurtainActions.MinimizeFront);
        step.State.Exit.ShouldBeTrue();
    }

    [Fact]
    public void A_store_in_front_when_the_time_comes_is_minimized_and_the_way_out_shows_up()
    {
        At(Opened(CurtainKind.Launch), 15, CurtainFront.KnownLauncher).Actions.ShouldBe(CurtainActions.MinimizeFront | CurtainActions.ShowAttention);
    }

    [Fact]
    public void A_hidden_store_is_asked_about_at_the_same_15_seconds_with_the_way_out_on_B()
    {
        CurtainState hidden = At(Opened(CurtainKind.Launch), 1, CurtainFront.KnownLauncher).State;

        At(hidden, 14.75).Actions.ShouldBe(CurtainActions.None);
        CurtainStep step = At(hidden, 15);

        step.Actions.ShouldBe(CurtainActions.ShowAttention);
        (step.State.Phase, step.State.QuietAsk, step.State.Exit).ShouldBe((CurtainPhase.Attention, true, true));
    }

    [Theory]
    [InlineData(CurtainKind.Launch)]
    [InlineData(CurtainKind.GameEnded)]
    public void B_on_the_question_about_a_store_is_the_way_out_too(CurtainKind kind)
    {
        CurtainState asked = AskedAboutAStore(kind);

        asked.Exit.ShouldBeTrue();
        CurtainStep step = CurtainRule.TakeExit(asked, _t0.AddSeconds(10), _on);

        step.Actions.ShouldBe(CurtainActions.HideAttention | CurtainActions.FocusPlaynite | CurtainActions.UpdateContent);
        step.State.Kind.ShouldBe(CurtainKind.BackToPlaynite);
    }

    [Fact]
    public void With_the_switch_off_the_question_about_a_store_has_no_way_out()
    {
        CurtainState state = Open(CurtainKind.Launch);

        CurtainRule.Tick(state, CurtainFront.WaitingLauncher, _t0.AddSeconds(1), _timings).State.Exit.ShouldBeFalse();
    }

    [Theory]
    [InlineData(12, CurtainActions.HideAttention, false)]
    [InlineData(16, CurtainActions.ShowAttention, true)]
    public void The_store_that_leaves_by_itself_leaves_the_way_out_once_its_time_came(double seconds, CurtainActions actions, bool exit)
    {
        CurtainStep step = At(AskedAboutAStore(CurtainKind.Launch), seconds);

        step.Actions.ShouldBe(actions);
        (step.State.Phase, step.State.Exit).ShouldBe((CurtainPhase.Covering, exit));
    }

    [Fact]
    public void A_shows_the_store_and_the_way_out_goes_with_the_curtain()
    {
        CurtainStep step = CurtainRule.PressA(AskedAboutAStore(CurtainKind.Launch), _t0.AddSeconds(10));

        step.Actions.ShouldBe(CurtainActions.HideAttention | CurtainActions.Retract);
        step.State.Exit.ShouldBeFalse();
    }

    // The store the person went to see left the front (D-LOJA-FECHADA-CORTINA). It may be about to open the game, so the curtain does
    // not go back to Playnite at once.
    [Theory]
    [InlineData(CurtainKind.Launch)]
    [InlineData(CurtainKind.Connect)]
    [InlineData(CurtainKind.GameEnded)]
    public void The_curtain_that_comes_back_after_the_store_already_has_the_way_out(CurtainKind kind)
    {
        CurtainStep step = At(SeeingTheStore(kind), 60);

        step.Actions.ShouldBe(CurtainActions.Show | CurtainActions.ShowAttention);
        (step.State.Phase, step.State.Kind, step.State.Exit).ShouldBe((CurtainPhase.Covering, kind, true));
        At(step.State, 60.25).Actions.ShouldBe(CurtainActions.None);
    }

    [Fact]
    public void With_no_game_30_seconds_after_the_store_it_goes_back_to_Playnite_by_itself()
    {
        CurtainState back = At(SeeingTheStore(CurtainKind.Launch), 60).State;

        At(back, 89.75).Actions.ShouldBe(CurtainActions.None);
        CurtainStep step = At(back, 90);

        step.State.Kind.ShouldBe(CurtainKind.BackToPlaynite);
        step.Actions.ShouldBe(CurtainActions.FocusPlaynite | CurtainActions.NoticeTimeout | CurtainActions.UpdateContent);
    }

    [Theory]
    [InlineData(CurtainKind.Connect)]
    [InlineData(CurtainKind.GameEnded)]
    public void Only_a_start_has_the_shorter_limit_after_the_store(CurtainKind kind) =>
        At(SeeingTheStore(kind), 60).State.Deadline.ShouldBe(_t0.AddSeconds(60) + _on.LimitOf(kind));

    [Fact]
    public void The_game_that_opens_after_the_store_takes_the_curtain()
    {
        CurtainState back = At(SeeingTheStore(CurtainKind.Launch), 60).State;

        CurtainState seen = At(back, 60.5, CurtainFront.Target).State;

        At(seen, 60.75, CurtainFront.Target).ShouldBe(new CurtainStep(CurtainState.Hidden, CurtainActions.Hide));
    }

    [Fact]
    public void A_store_that_shows_up_again_is_minimized_and_not_asked_about_twice()
    {
        CurtainState state = At(SeeingTheStore(CurtainKind.Launch), 60).State;
        for (double seconds = 60.25; seconds < 89; seconds += 0.25)
        {
            CurtainStep step = At(state, seconds, CurtainFront.KnownLauncher);
            step.Actions.ShouldBe(CurtainActions.MinimizeFront);
            state = step.State;
        }

        state.Exit.ShouldBeTrue();
    }

    [Fact]
    public void B_after_the_store_goes_back_to_Playnite()
    {
        CurtainState back = At(SeeingTheStore(CurtainKind.Launch), 60).State;

        CurtainRule.TakeExit(back, _t0.AddSeconds(62), _on).State.Kind.ShouldBe(CurtainKind.BackToPlaynite);
    }

    [Fact]
    public void Going_back_to_Playnite_has_no_way_out_after_the_store_either()
    {
        CurtainStep step = At(SeeingTheStore(CurtainKind.BackToPlaynite), 60);

        (step.Actions, step.State.Exit).ShouldBe((CurtainActions.Show, false));
    }

    [Fact]
    public void With_the_switch_off_the_curtain_after_the_store_is_the_one_of_before()
    {
        CurtainStep step = CurtainRule.Tick(SeeingTheStore(CurtainKind.Launch), CurtainFront.Other, _t0.AddSeconds(60), _timings);

        step.Actions.ShouldBe(CurtainActions.Show);
        (step.State.Exit, step.State.Deadline).ShouldBe((false, _t0.AddSeconds(60) + _timings.Launch));
        CurtainRule.Tick(step.State, CurtainFront.Other, _t0.AddSeconds(110), _timings).Actions.ShouldBe(CurtainActions.None);
    }

    // The game that does not close (CE1).
    [Fact]
    public void The_question_about_the_game_takes_the_place_of_the_way_out()
    {
        CurtainStep step = CurtainRule.AskAboutGame(WithExit(CurtainKind.GameEnded), StuckUntil(75), _t0.AddSeconds(45), _on);

        step.Actions.ShouldBe(CurtainActions.ShowAttention);
        (step.State.AboutGame, step.State.Exit).ShouldBe((GameQuestion.Stuck, false));
        CurtainRule.TakeExit(step.State, _t0.AddSeconds(46), _on).Actions.ShouldBe(CurtainActions.None);
    }

    [Fact]
    public void Once_the_person_ends_the_game_the_way_out_waits_again()
    {
        CurtainState asked = CurtainRule.AskAboutGame(WithExit(CurtainKind.GameEnded), StuckUntil(75), _t0.AddSeconds(45), _on).State;

        CurtainState ended = CurtainRule.AnswerAboutGame(asked, end: true, _t0.AddSeconds(50), _on).State;

        ended.ExitAt.ShouldBe(_t0.AddSeconds(65));
        At(ended, 50.25, CurtainFront.NotInTheWay).Actions.ShouldBe(CurtainActions.None);
    }

    [Fact]
    public void A_question_that_goes_away_by_itself_brings_the_way_out_back()
    {
        CurtainState asked = CurtainRule.AskAboutGame(WithExit(CurtainKind.Close), new LiveGameQuestion(GameQuestion.StillOpen, _t0.AddSeconds(45)), _t0.AddSeconds(19), _on).State;

        CurtainState on = CurtainRule.AskAboutGame(asked, question: null, _t0.AddSeconds(25), _on).State;

        At(on, 25.25).Actions.ShouldBe(CurtainActions.ShowAttention);
    }

    /// <summary>The person pressed A 10 s after the curtain opened and looks at the store.</summary>
    private static CurtainState SeeingTheStore(CurtainKind kind) => CurtainRule.PressA(AskedAboutAStore(kind), _t0.AddSeconds(10)).State;

    private static LiveGameQuestion StuckUntil(double seconds) => new(GameQuestion.Stuck, _t0.AddSeconds(seconds));

    /// <summary>A store that kept coming to the front until the curtain asked about it, 9 s after it opened.</summary>
    private static CurtainState AskedAboutAStore(CurtainKind kind)
    {
        CurtainState state = Opened(kind);
        for (int second = 1; second <= 9; second++)
        {
            state = At(state, second, CurtainFront.KnownLauncher).State;
        }

        state.Phase.ShouldBe(CurtainPhase.Attention);
        return state;
    }
}

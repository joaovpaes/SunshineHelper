using Shouldly;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Domain.Tests.Session;

/// <summary>What to do with the programs that keep the stream open (CE3, addendum CE3 of ADR 0068; option A of the author).</summary>
public sealed class StreamLeftoverRuleTests
{
    private static readonly TimeSpan _early = StreamLeftoverRule.ClosesWithin - TimeSpan.FromMilliseconds(1);
    private static readonly TimeSpan _late = StreamLeftoverRule.ClosesWithin;

    [Fact]
    public void A_program_has_15_s_to_close() => StreamLeftoverRule.ClosesWithin.ShouldBe(TimeSpan.FromSeconds(15));

    [Theory]
    [InlineData(LeftoverKind.Store, true, LeftoverAction.Ask)]
    [InlineData(LeftoverKind.Store, false, LeftoverAction.Wait)]
    [InlineData(LeftoverKind.Other, true, LeftoverAction.Ask)]
    [InlineData(LeftoverKind.Other, false, LeftoverAction.Wait)]
    [InlineData(LeftoverKind.Protected, true, LeftoverAction.Wait)]
    [InlineData(LeftoverKind.OutOfReach, true, LeftoverAction.LeaveAlone)]
    public void Before_the_limit_a_window_is_asked_and_nothing_is_ended(LeftoverKind kind, bool window, LeftoverAction expected) =>
        Decide(_early, new StreamLeftover(kind, window)).ShouldBe([expected]);

    [Theory]
    [InlineData(LeftoverKind.Store, true, LeftoverAction.End)]
    [InlineData(LeftoverKind.Store, false, LeftoverAction.End)]
    [InlineData(LeftoverKind.Other, false, LeftoverAction.End)]
    [InlineData(LeftoverKind.Other, true, LeftoverAction.AskPerson)]
    [InlineData(LeftoverKind.Protected, true, LeftoverAction.AskPerson)]
    [InlineData(LeftoverKind.Protected, false, LeftoverAction.AskPerson)]
    [InlineData(LeftoverKind.OutOfReach, true, LeftoverAction.LeaveAlone)]
    [InlineData(LeftoverKind.OutOfReach, false, LeftoverAction.LeaveAlone)]
    public void After_the_limit_a_store_is_ended_and_the_person_decides_the_rest(LeftoverKind kind, bool window, LeftoverAction expected) =>
        Decide(_late, new StreamLeftover(kind, window)).ShouldBe([expected]);

    // The store may be what the program the person wants to keep depends on.
    [Fact]
    public void Nobody_is_ended_while_the_person_has_something_to_decide() =>
        Decide(
            _late,
            new StreamLeftover(LeftoverKind.Store, HasWindow: true),
            new StreamLeftover(LeftoverKind.Other, HasWindow: true),
            new StreamLeftover(LeftoverKind.Other, HasWindow: false))
            .ShouldBe([LeftoverAction.Wait, LeftoverAction.AskPerson, LeftoverAction.Wait]);

    [Fact]
    public void What_the_app_cannot_reach_does_not_stop_the_rest() =>
        Decide(_late, new StreamLeftover(LeftoverKind.OutOfReach, HasWindow: true), new StreamLeftover(LeftoverKind.Store, HasWindow: false))
            .ShouldBe([LeftoverAction.LeaveAlone, LeftoverAction.End]);

    [Fact]
    public void The_person_has_30_s_to_answer() => StreamLeftoverRule.AnswerWithin.ShouldBe(TimeSpan.FromSeconds(30));

    [Theory]
    [InlineData(LeftoverKind.Other, LeftoverAction.End)]
    [InlineData(LeftoverKind.Protected, LeftoverAction.End)]
    [InlineData(LeftoverKind.OutOfReach, LeftoverAction.LeaveAlone)]
    public void What_the_person_chose_to_end_is_ended_unless_it_is_out_of_reach(LeftoverKind kind, LeftoverAction expected) =>
        Decide(_late, new StreamLeftover(kind, HasWindow: true, Chosen: true)).ShouldBe([expected]);

    // Another window that shows up after the answer was in no question: it stays, and does not undo the answer.
    [Fact]
    public void A_program_the_person_was_not_asked_about_does_not_save_the_chosen_one() =>
        Decide(
            _late,
            new StreamLeftover(LeftoverKind.Other, HasWindow: true, Chosen: true),
            new StreamLeftover(LeftoverKind.Other, HasWindow: true),
            new StreamLeftover(LeftoverKind.Store, HasWindow: true))
            .ShouldBe([LeftoverAction.End, LeftoverAction.AskPerson, LeftoverAction.Wait]);

    [Fact]
    public void The_person_reads_the_name_of_what_only_they_can_decide_about() =>
        Named(
            _late,
            new StreamLeftover(LeftoverKind.Store, HasWindow: true),
            new StreamLeftover(LeftoverKind.Other, HasWindow: false),
            new StreamLeftover(LeftoverKind.Protected, HasWindow: false)).ShouldBe(2);

    [Theory]
    [InlineData(LeftoverKind.Store, false, 2)]
    [InlineData(LeftoverKind.Other, true, 2)]
    [InlineData(LeftoverKind.Other, false, 0)]
    public void Before_that_a_store_comes_first_and_then_what_has_a_window(LeftoverKind last, bool window, int named) =>
        Named(
            _early,
            new StreamLeftover(LeftoverKind.Other, HasWindow: false),
            new StreamLeftover(LeftoverKind.OutOfReach, HasWindow: false),
            new StreamLeftover(last, window)).ShouldBe(named);

    private static int Named(TimeSpan sinceAsked, params StreamLeftover[] left) => StreamLeftoverRule.Named(left, StreamLeftoverRule.Decide(left, sinceAsked));

    private static IReadOnlyList<LeftoverAction> Decide(TimeSpan sinceAsked, params StreamLeftover[] left) => StreamLeftoverRule.Decide(left, sinceAsked);
}

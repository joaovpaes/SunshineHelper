using Shouldly;
using SunshineHelper.Domain.Launcher;
using Xunit;

namespace SunshineHelper.Domain.Tests.Launcher;

public sealed class LaunchWaitRuleTests
{
    private static readonly TimeSpan _second = TimeSpan.FromSeconds(1);

    [Fact]
    public void KeepsWaitingWhileTheProgramHasNotAppearedYet()
    {
        LaunchWaitStep step = LaunchWaitRule.Next(LaunchWaitState.Initial, running: false, 29 * _second);

        step.Decision.ShouldBe(LaunchWaitDecision.KeepWaiting);
    }

    [Fact]
    public void GivesUpWhenTheProgramNeverAppears()
    {
        LaunchWaitStep step = LaunchWaitRule.Next(LaunchWaitState.Initial, running: false, 30 * _second);

        step.Decision.ShouldBe(LaunchWaitDecision.NeverAppeared);
    }

    [Fact]
    public void HasNoTimeLimitWhileTheProgramRuns()
    {
        LaunchWaitStep step = LaunchWaitRule.Next(LaunchWaitState.Initial, running: true, TimeSpan.FromDays(2));

        step.Decision.ShouldBe(LaunchWaitDecision.KeepWaiting);
        step.State.Appeared.ShouldBeTrue();
    }

    [Fact]
    public void ClosesOnlyAfterTwoEmptyReadingsInARow()
    {
        LaunchWaitState state = LaunchWaitRule.Next(LaunchWaitState.Initial, running: true, _second).State;

        LaunchWaitStep first = LaunchWaitRule.Next(state, running: false, 2 * _second);
        LaunchWaitStep second = LaunchWaitRule.Next(first.State, running: false, 3 * _second);

        first.Decision.ShouldBe(LaunchWaitDecision.KeepWaiting);
        second.Decision.ShouldBe(LaunchWaitDecision.Closed);
    }

    [Fact]
    public void AProgramThatComesBackStartsTheCountAgain()
    {
        LaunchWaitState state = LaunchWaitRule.Next(LaunchWaitState.Initial, running: true, _second).State;
        state = LaunchWaitRule.Next(state, running: false, 2 * _second).State;
        state = LaunchWaitRule.Next(state, running: true, 3 * _second).State;

        LaunchWaitStep step = LaunchWaitRule.Next(state, running: false, 40 * _second);

        step.Decision.ShouldBe(LaunchWaitDecision.KeepWaiting);
    }
}

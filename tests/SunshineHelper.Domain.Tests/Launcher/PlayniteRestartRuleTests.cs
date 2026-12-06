using Shouldly;
using SunshineHelper.Domain.Launcher;
using Xunit;

namespace SunshineHelper.Domain.Tests.Launcher;

public sealed class PlayniteRestartRuleTests
{
    [Fact]
    public void RestartsWhenOnlyFullscreenIsOpenAndNoGameRuns()
    {
        PlayniteRestartRule.Decide(switchOn: true, fullscreenOpen: true, desktopOpen: false, gameRunning: false)
            .ShouldBe(PlayniteRestartDecision.Restart);
    }

    [Theory]
    [InlineData(false, true, false, false, PlayniteRestartDecision.SwitchOff)]
    [InlineData(true, false, false, false, PlayniteRestartDecision.NotOpen)]
    [InlineData(true, true, true, false, PlayniteRestartDecision.DesktopOpen)]
    [InlineData(true, true, false, true, PlayniteRestartDecision.GameRunning)]
    public void KeepsTheCurrentBehaviourWhenAnyConditionFails(bool on, bool fullscreen, bool desktop, bool game, PlayniteRestartDecision expected)
    {
        PlayniteRestartRule.Decide(on, fullscreen, desktop, game).ShouldBe(expected);
    }

    [Fact]
    public void TheSwitchWinsOverEverythingElse()
    {
        PlayniteRestartRule.Decide(switchOn: false, fullscreenOpen: false, desktopOpen: true, gameRunning: true)
            .ShouldBe(PlayniteRestartDecision.SwitchOff);
    }
}

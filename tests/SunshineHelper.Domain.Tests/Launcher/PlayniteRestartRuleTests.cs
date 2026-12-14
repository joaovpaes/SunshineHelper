using Shouldly;
using SunshineHelper.Domain.Launcher;
using Xunit;

namespace SunshineHelper.Domain.Tests.Launcher;

public sealed class PlayniteRestartRuleTests
{
    [Fact]
    public void RestartsWhenOnlyFullscreenIsOpenAndNoGameRuns()
    {
        PlayniteRestartRule.Decide(switchOn: true, desktopSwitchOn: false, fullscreenOpen: true, desktopOpen: false, gameRunning: false)
            .ShouldBe(PlayniteRestartDecision.Restart);
    }

    [Theory]
    [InlineData(false, true, false, false, PlayniteRestartDecision.SwitchOff)]
    [InlineData(true, false, false, false, PlayniteRestartDecision.NotOpen)]
    [InlineData(true, true, true, false, PlayniteRestartDecision.DesktopOpen)]
    [InlineData(true, true, false, true, PlayniteRestartDecision.GameRunning)]
    public void KeepsTheCurrentBehaviourWhenAnyConditionFails(bool on, bool fullscreen, bool desktop, bool game, PlayniteRestartDecision expected)
    {
        PlayniteRestartRule.Decide(on, desktopSwitchOn: false, fullscreen, desktop, game).ShouldBe(expected);
    }

    [Fact]
    public void TheSwitchWinsOverEverythingElse()
    {
        PlayniteRestartRule.Decide(switchOn: false, desktopSwitchOn: false, fullscreenOpen: false, desktopOpen: true, gameRunning: true)
            .ShouldBe(PlayniteRestartDecision.SwitchOff);
    }

    // Addendum 10 (D-STREAM-NAO-PARA): desktop Playnite opens the fullscreen one outside the gate's lineage.
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void RestartsAnOpenDesktopPlayniteWhenItsSwitchIsOn(bool fullscreenSwitch, bool fullscreenOpen)
    {
        PlayniteRestartRule.Decide(fullscreenSwitch, desktopSwitchOn: true, fullscreenOpen, desktopOpen: true, gameRunning: false)
            .ShouldBe(PlayniteRestartDecision.Restart);
    }

    [Fact]
    public void NeverRestartsDesktopPlayniteWhileAGameRuns()
    {
        PlayniteRestartRule.Decide(switchOn: true, desktopSwitchOn: true, fullscreenOpen: false, desktopOpen: true, gameRunning: true)
            .ShouldBe(PlayniteRestartDecision.GameRunning);
    }

    [Fact]
    public void TheDesktopSwitchAloneDoesNotTouchAFullscreenPlaynite()
    {
        PlayniteRestartRule.Decide(switchOn: false, desktopSwitchOn: true, fullscreenOpen: true, desktopOpen: false, gameRunning: false)
            .ShouldBe(PlayniteRestartDecision.SwitchOff);
    }

    [Fact]
    public void WithTheDesktopSwitchOffAnOpenDesktopPlayniteIsLeftAlone()
    {
        PlayniteRestartRule.Decide(switchOn: true, desktopSwitchOn: false, fullscreenOpen: false, desktopOpen: true, gameRunning: false)
            .ShouldBe(PlayniteRestartDecision.DesktopOpen);
    }
}

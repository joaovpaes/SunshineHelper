using Shouldly;
using SunshineHelper.Domain.Launcher;
using Xunit;

namespace SunshineHelper.Domain.Tests.Launcher;

public sealed class PlayniteRestartRuleTests
{
    [Fact]
    public void RestartsWhenOnlyFullscreenIsOpenAndNoGameRuns()
    {
        PlayniteRestartRule.Decide(fullscreenOpen: true, desktopOpen: false, gameRunning: false)
            .ShouldBe(PlayniteRestartDecision.Restart);
    }

    [Theory]
    [InlineData(false, false, false, PlayniteRestartDecision.NotOpen)]
    [InlineData(false, false, true, PlayniteRestartDecision.NotOpen)]
    [InlineData(true, false, true, PlayniteRestartDecision.GameRunning)]
    [InlineData(true, true, true, PlayniteRestartDecision.GameRunning)]
    public void KeepsTheCurrentBehaviourWhenAnyConditionFails(bool fullscreen, bool desktop, bool game, PlayniteRestartDecision expected)
    {
        PlayniteRestartRule.Decide(fullscreen, desktop, game).ShouldBe(expected);
    }

    // Addendum 10 (D-STREAM-NAO-PARA): desktop Playnite opens the fullscreen one outside the gate's lineage.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RestartsAnOpenDesktopPlaynite(bool fullscreenOpen)
    {
        PlayniteRestartRule.Decide(fullscreenOpen, desktopOpen: true, gameRunning: false)
            .ShouldBe(PlayniteRestartDecision.Restart);
    }

    [Fact]
    public void NeverRestartsDesktopPlayniteWhileAGameRuns()
    {
        PlayniteRestartRule.Decide(fullscreenOpen: false, desktopOpen: true, gameRunning: true)
            .ShouldBe(PlayniteRestartDecision.GameRunning);
    }
}

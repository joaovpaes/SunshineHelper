using Shouldly;
using SunshineHelper.Domain.Launcher;
using Xunit;

namespace SunshineHelper.Domain.Tests.Launcher;

// Addendum 11 of docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md (D-MODO-JANELA-NAO-ENCERRA).
public sealed class PlayniteModeSwitchRuleTests
{
    [Fact]
    public void ShutsDownTheDesktopPlayniteThatTookOverDuringTheStream()
    {
        PlayniteModeSwitchRule.Decide(desktopOpenAtStart: false, desktopOpen: true, gameRunning: false)
            .ShouldBe(PlayniteModeSwitchDecision.ShutDownDesktop);
    }

    [Theory]
    [InlineData(false, false, false, PlayniteModeSwitchDecision.NoDesktop)]
    [InlineData(true, true, false, PlayniteModeSwitchDecision.OpenBefore)]
    [InlineData(false, true, true, PlayniteModeSwitchDecision.GameRunning)]
    public void LeavesPlayniteAloneWhenAnyConditionFails(bool atStart, bool desktop, bool game, PlayniteModeSwitchDecision expected)
    {
        PlayniteModeSwitchRule.Decide(atStart, desktop, game).ShouldBe(expected);
    }

    [Fact]
    public void WithoutADesktopPlayniteThereIsNothingToDecide()
    {
        PlayniteModeSwitchRule.Decide(desktopOpenAtStart: true, desktopOpen: false, gameRunning: true)
            .ShouldBe(PlayniteModeSwitchDecision.NoDesktop);
    }
}

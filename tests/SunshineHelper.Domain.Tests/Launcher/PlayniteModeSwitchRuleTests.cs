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
        PlayniteModeSwitchRule.Decide(switchOn: true, desktopOpenAtStart: false, desktopOpen: true, gameRunning: false)
            .ShouldBe(PlayniteModeSwitchDecision.ShutDownDesktop);
    }

    [Theory]
    [InlineData(true, false, false, false, PlayniteModeSwitchDecision.NoDesktop)]
    [InlineData(false, false, true, false, PlayniteModeSwitchDecision.SwitchOff)]
    [InlineData(true, true, true, false, PlayniteModeSwitchDecision.OpenBefore)]
    [InlineData(true, false, true, true, PlayniteModeSwitchDecision.GameRunning)]
    public void LeavesPlayniteAloneWhenAnyConditionFails(bool on, bool atStart, bool desktop, bool game, PlayniteModeSwitchDecision expected)
    {
        PlayniteModeSwitchRule.Decide(on, atStart, desktop, game).ShouldBe(expected);
    }

    [Fact]
    public void WithoutADesktopPlayniteThereIsNothingToDecide()
    {
        PlayniteModeSwitchRule.Decide(switchOn: false, desktopOpenAtStart: true, desktopOpen: false, gameRunning: true)
            .ShouldBe(PlayniteModeSwitchDecision.NoDesktop);
    }
}

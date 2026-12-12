using Shouldly;
using SunshineHelper.Domain.Launcher;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Domain.Tests.Launcher;

public sealed class SilentLaunchRuleTests
{
    private static readonly Dictionary<string, bool> _noChoices = [];

    [Fact]
    public void Opens_an_installed_and_closed_Steam_by_default()
    {
        SilentLaunchRule.ToOpen([CurtainLauncher.Steam], running: [], _noChoices)
            .ShouldBe([CurtainLauncher.Steam]);
    }

    [Fact]
    public void Never_opens_a_launcher_that_is_already_running()
    {
        SilentLaunchRule.ToOpen([CurtainLauncher.Steam], running: [CurtainLauncher.Steam], _noChoices)
            .ShouldBeEmpty();
    }

    [Fact]
    public void Never_opens_a_launcher_that_is_not_installed()
    {
        SilentLaunchRule.ToOpen(installed: [], running: [], _noChoices).ShouldBeEmpty();
    }

    [Fact]
    public void Leaves_predicted_launchers_closed_by_default()
    {
        SilentLaunchRule.ToOpen([CurtainLauncher.Gog, CurtainLauncher.Ea, CurtainLauncher.BattleNet], running: [], _noChoices)
            .ShouldBeEmpty();
    }

    [Fact]
    public void Opens_a_predicted_launcher_the_person_turned_on()
    {
        var choices = new Dictionary<string, bool> { ["ea"] = true };

        SilentLaunchRule.ToOpen([CurtainLauncher.Steam, CurtainLauncher.Ea], running: [], choices)
            .ShouldBe([CurtainLauncher.Steam, CurtainLauncher.Ea], ignoreOrder: true);
    }

    [Fact]
    public void A_launcher_without_a_silent_parameter_stays_closed_even_when_turned_on()
    {
        var choices = new Dictionary<string, bool> { ["xbox"] = true, ["epic"] = true };

        SilentLaunchRule.ToOpen([CurtainLauncher.Xbox, CurtainLauncher.Epic], running: [], choices).ShouldBeEmpty();
    }

    [Fact]
    public void The_person_can_turn_Steam_off()
    {
        var choices = new Dictionary<string, bool> { ["steam"] = false };

        SilentLaunchRule.ToOpen([CurtainLauncher.Steam], running: [], choices).ShouldBeEmpty();
    }

    [Fact]
    public void Unknown_ids_in_the_choices_are_ignored()
    {
        var choices = new Dictionary<string, bool> { ["origin"] = true };

        SilentLaunchRule.ToOpen([CurtainLauncher.Steam], running: [], choices).ShouldBe([CurtainLauncher.Steam]);
    }

    [Theory]
    [InlineData(CurtainLauncher.Steam, true)]
    [InlineData(CurtainLauncher.Gog, false)]
    public void IsOn_reads_the_choice_or_the_catalog_default(CurtainLauncher launcher, bool expected)
    {
        SilentLaunchRule.IsOn(launcher, _noChoices).ShouldBe(expected);
    }
}

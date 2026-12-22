using Shouldly;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Domain.Tests.Transitions;

/// <summary>E24d: which store a process belongs to (docs/matriz-launchers.md).</summary>
public sealed class KnownLaunchersTests
{
    [Theory]
    [InlineData("steamwebhelper", CurtainLauncher.Steam)]
    [InlineData("riot client", CurtainLauncher.Riot)]
    [InlineData("RiotClientServices", CurtainLauncher.Riot)]
    [InlineData("REDlauncher", CurtainLauncher.Red)]
    [InlineData("Amazon Games UI", CurtainLauncher.Amazon)]
    [InlineData("itch", CurtainLauncher.Itch)]
    [InlineData("HYP", CurtainLauncher.HoYoPlay)]
    public void A_name_only_one_store_uses_is_enough(string process, CurtainLauncher expected)
    {
        KnownLaunchers.Of(process).ShouldBe(expected);
        KnownLaunchers.CandidateOf(process).ShouldBeNull();
    }

    [Theory]
    [InlineData("Launcher")]
    [InlineData("launcherpatcher")]
    public void A_name_that_games_also_use_is_only_a_candidate(string process)
    {
        KnownLaunchers.Of(process).ShouldBeNull();
        KnownLaunchers.CandidateOf(process).ShouldBe(CurtainLauncher.Rockstar);
    }

    [Fact]
    public void Only_Rockstar_has_no_name_of_its_own()
    {
        Enum.GetValues<CurtainLauncher>().Where(launcher => KnownLaunchers.ProcessNamesOf(launcher).Count == 0)
            .ShouldBe([CurtainLauncher.Rockstar]);
    }

    [Fact]
    public void A_game_is_not_a_store()
    {
        KnownLaunchers.Of("Charlie").ShouldBeNull();
        KnownLaunchers.CandidateOf("Charlie").ShouldBeNull();
    }
}

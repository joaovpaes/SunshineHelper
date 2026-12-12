using Shouldly;
using SunshineHelper.Domain.Launcher;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Domain.Tests.Launcher;

public sealed class LauncherCatalogTests
{
    [Fact]
    public void Has_one_entry_for_each_launcher_the_curtain_knows()
    {
        LauncherCatalog.All.Select(entry => entry.Launcher).ShouldBe(Enum.GetValues<CurtainLauncher>(), ignoreOrder: true);
        LauncherCatalog.All.Select(entry => entry.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count()
            .ShouldBe(LauncherCatalog.All.Count);
    }

    [Fact]
    public void Only_Steam_opens_silently_by_default()
    {
        LauncherCatalog.All.Where(entry => entry.SilentOpenByDefault).Select(entry => entry.Launcher)
            .ShouldBe([CurtainLauncher.Steam]);
    }

    [Fact]
    public void Only_Steam_and_Xbox_are_tested()
    {
        LauncherCatalog.All.Where(entry => entry.State == LauncherTestState.Tested).Select(entry => entry.Launcher)
            .ShouldBe([CurtainLauncher.Steam, CurtainLauncher.Xbox], ignoreOrder: true);
    }

    [Theory]
    [InlineData(CurtainLauncher.Steam, LauncherClass.Silent)]
    [InlineData(CurtainLauncher.Xbox, LauncherClass.CurtainOnly)]
    [InlineData(CurtainLauncher.Gog, LauncherClass.Uncertain)]
    [InlineData(CurtainLauncher.Ea, LauncherClass.Uncertain)]
    [InlineData(CurtainLauncher.Ubisoft, LauncherClass.Uncertain)]
    [InlineData(CurtainLauncher.Epic, LauncherClass.Uncertain)]
    [InlineData(CurtainLauncher.BattleNet, LauncherClass.Uncertain)]
    public void Class_follows_the_launcher_matrix(CurtainLauncher launcher, LauncherClass expected)
    {
        LauncherCatalog.Of(launcher).Class.ShouldBe(expected);
    }

    [Theory]
    [InlineData(CurtainLauncher.Xbox)]
    [InlineData(CurtainLauncher.Gog)]
    [InlineData(CurtainLauncher.Ubisoft)]
    [InlineData(CurtainLauncher.Epic)]
    public void Launchers_without_a_silent_parameter_can_never_be_opened(CurtainLauncher launcher)
    {
        LauncherCatalog.Of(launcher).SilentArguments.ShouldBeNull();
    }

    [Fact]
    public void Only_Steam_has_a_known_graceful_exit()
    {
        LauncherCatalog.All.Where(entry => entry.GracefulExitArguments is not null).Select(entry => entry.Launcher)
            .ShouldBe([CurtainLauncher.Steam]);
        LauncherCatalog.Of(CurtainLauncher.Steam).GracefulExitArguments.ShouldBe("-shutdown");
        LauncherCatalog.Of(CurtainLauncher.Steam).SilentArguments.ShouldBe("-silent");
    }

    [Theory]
    [InlineData("steam", CurtainLauncher.Steam)]
    [InlineData("STEAM", CurtainLauncher.Steam)]
    [InlineData("battlenet", CurtainLauncher.BattleNet)]
    public void Finds_an_entry_by_its_settings_id(string id, CurtainLauncher expected)
    {
        LauncherCatalog.ById(id)!.Launcher.ShouldBe(expected);
    }

    [Fact]
    public void An_unknown_id_is_not_an_entry()
    {
        LauncherCatalog.ById("origin").ShouldBeNull();
    }
}

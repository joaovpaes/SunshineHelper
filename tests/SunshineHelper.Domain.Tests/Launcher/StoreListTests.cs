using Shouldly;
using SunshineHelper.Domain.Launcher;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Domain.Tests.Launcher;

/// <summary>E24d: the rows of the "Game stores" card of the General screen (docs/adr/0057, addendum E24d).</summary>
public sealed class StoreListTests
{
    private static readonly Dictionary<string, bool> _noChoices = [];

    private static StoreRow Row(CurtainLauncher launcher, CurtainLauncher[] installed, Dictionary<string, bool>? choices = null) =>
        StoreList.Rows(installed, choices ?? _noChoices).Single(row => row.Launcher == launcher);

    [Fact]
    public void Every_store_has_a_row_and_the_ones_with_a_switch_come_first()
    {
        IReadOnlyList<StoreRow> rows = StoreList.Rows([], _noChoices);

        rows.Select(row => row.Launcher).ShouldBe(LauncherCatalog.All.Select(entry => entry.Launcher), ignoreOrder: true);
        rows.TakeWhile(row => row.HasSwitch).Select(row => row.Launcher)
            .ShouldBe([CurtainLauncher.Steam, CurtainLauncher.Ea, CurtainLauncher.BattleNet, CurtainLauncher.Itch]);
        rows.Skip(4).ShouldAllBe(row => !row.HasSwitch);
    }

    [Theory]
    [InlineData(CurtainLauncher.Steam, StoreDetail.ClosesAfter)]
    [InlineData(CurtainLauncher.Itch, StoreDetail.ClosesAfter)]
    [InlineData(CurtainLauncher.Ea, StoreDetail.StaysOpen)]
    [InlineData(CurtainLauncher.BattleNet, StoreDetail.StaysOpen)]
    [InlineData(CurtainLauncher.Riot, StoreDetail.WaitsForPlay)]
    [InlineData(CurtainLauncher.Red, StoreDetail.WaitsForPlay)]
    [InlineData(CurtainLauncher.Xbox, StoreDetail.CurtainOnly)]
    [InlineData(CurtainLauncher.Rockstar, StoreDetail.CurtainOnly)]
    public void The_row_says_what_the_app_does_with_the_store(CurtainLauncher launcher, StoreDetail expected)
    {
        Row(launcher, [launcher]).Detail.ShouldBe(expected);
    }

    [Fact]
    public void A_store_with_a_switch_that_is_not_installed_cannot_be_turned_on()
    {
        StoreRow row = Row(CurtainLauncher.Ea, [CurtainLauncher.Steam]);

        row.HasSwitch.ShouldBeTrue();
        row.Installed.ShouldBeFalse();
        row.Detail.ShouldBe(StoreDetail.NotFound);
    }

    [Fact]
    public void A_store_without_a_switch_is_never_called_missing()
    {
        // The app does not look for it, so it cannot say it is not there.
        Row(CurtainLauncher.Gog, []).Detail.ShouldBe(StoreDetail.CurtainOnly);
    }

    [Fact]
    public void Only_Steam_is_on_from_the_start_and_the_choice_wins()
    {
        CurtainLauncher[] installed = [CurtainLauncher.Steam, CurtainLauncher.Ea];

        StoreList.Rows(installed, _noChoices).Where(row => row.On).Select(row => row.Launcher).ShouldBe([CurtainLauncher.Steam]);
        Row(CurtainLauncher.Steam, installed, new() { ["steam"] = false }).On.ShouldBeFalse();
        Row(CurtainLauncher.Ea, installed, new() { ["ea"] = true }).On.ShouldBeTrue();
    }

    [Fact]
    public void Only_Steam_and_Xbox_go_without_the_predicted_label()
    {
        StoreList.Rows([], _noChoices).Where(row => !row.Predicted).Select(row => row.Launcher)
            .ShouldBe([CurtainLauncher.Steam, CurtainLauncher.Xbox]);
    }

    [Fact]
    public void A_new_choice_keeps_the_others_and_replaces_the_same_store_written_another_way()
    {
        var before = new Dictionary<string, bool> { ["EA"] = false, ["steam"] = false, ["other"] = true };

        IReadOnlyDictionary<string, bool> after = StoreList.Choose(before, CurtainLauncher.Ea, on: true);

        after.ShouldBe(new Dictionary<string, bool> { ["steam"] = false, ["other"] = true, ["ea"] = true }, ignoreOrder: true);
        SilentLaunchRule.IsOn(CurtainLauncher.Ea, after).ShouldBeTrue();
        before["EA"].ShouldBeFalse("the settings in use are not touched");
    }
}

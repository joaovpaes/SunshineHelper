using Shouldly;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Domain.Tests.Transitions;

public class CurtainCoverRuleTests
{
    private static readonly DateTime _date = new(2026, 12, 12, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void The_copy_of_a_cover_changes_with_its_file()
    {
        string name = CurtainCoverRule.CoverName(@"C:\art\a.png", _date, 10);

        name.ShouldEndWith(".jpg");
        CurtainCoverRule.CoverName(@"c:\ART\A.PNG", _date, 10).ShouldBe(name);
        CurtainCoverRule.CoverName(@"C:\art\a.png", _date.AddSeconds(1), 10).ShouldNotBe(name);
        CurtainCoverRule.CoverName(@"C:\art\a.png", _date, 11).ShouldNotBe(name);
    }

    [Fact]
    public void The_icon_of_a_game_goes_by_its_name()
    {
        CurtainCoverRule.IconName("Ashen Keep").ShouldBe(CurtainCoverRule.IconName("ashen keep "));
        CurtainCoverRule.IconName("Ashen Keep").ShouldNotBe(CurtainCoverRule.IconName("Delta"));
        CurtainCoverRule.IconName("Delta").ShouldEndWith(".png");
    }

    [Theory]
    [InlineData(600, 900, 480, 720)]
    [InlineData(1920, 1080, 1138, 640)]
    [InlineData(48, 64, 480, 640)]
    public void A_cover_is_scaled_to_fill_the_card(int width, int height, int scaledWidth, int scaledHeight) =>
        CurtainCoverRule.Fill(width, height).ShouldBe((scaledWidth, scaledHeight));

    [Fact]
    public void Past_the_limit_the_oldest_copies_go()
    {
        CurtainCacheFile[] files =
        [
            new("new", 40, _date.AddDays(2)),
            new("old", 30, _date),
            new("middle", 30, _date.AddDays(1)),
        ];

        CurtainCoverRule.ToDiscard(files, 100).ShouldBeEmpty();
        CurtainCoverRule.ToDiscard(files, 75).ShouldBe(["old"]);
        CurtainCoverRule.ToDiscard(files, 50).ShouldBe(["old", "middle"]);
    }
}

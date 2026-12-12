using Shouldly;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Domain.Tests.Transitions;

public sealed class CurtainCardStyleTests
{
    [Theory]
    [InlineData("Ashen Keep", "AK")]
    [InlineData("hollow  knight silksong", "HK")]
    [InlineData("Celeste", "C")]
    [InlineData("The Witcher 3: Wild Hunt", "TW")]
    [InlineData("  (Portal) 2 ", "P2")]
    [InlineData("!!!", "?")]
    [InlineData("", "?")]
    [InlineData(null, "?")]
    public void Initials_are_the_first_letter_or_digit_of_the_first_two_words(string? name, string expected) =>
        CurtainCardStyle.Initials(name).ShouldBe(expected);

    [Fact]
    public void The_colour_of_a_name_never_changes_and_ignores_case_and_outer_spaces()
    {
        // Fixed expected value: string.GetHashCode changes at every start, this one must not.
        CurtainCardStyle.ColorIndex("Ashen Keep").ShouldBe(CurtainCardStyle.ColorIndex("  ASHEN KEEP "));
        CurtainCardStyle.ColorIndex("a").ShouldBe((int)(0xE40C292Cu % CurtainCardStyle.ColorCount));
    }

    [Fact]
    public void Names_spread_over_all_the_colours()
    {
        var used = Enumerable.Range(0, 100).Select(i => CurtainCardStyle.ColorIndex($"Game {i}")).Distinct().ToList();

        used.Count.ShouldBe(CurtainCardStyle.ColorCount);
        used.ShouldAllBe(index => index >= 0 && index < CurtainCardStyle.ColorCount);
    }
}

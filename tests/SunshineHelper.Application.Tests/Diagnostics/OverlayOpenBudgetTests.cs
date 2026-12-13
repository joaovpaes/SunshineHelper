using Shouldly;
using SunshineHelper.Application.Diagnostics;
using Xunit;

namespace SunshineHelper.Application.Tests.Diagnostics;

/// <summary>UX3 (ADR 0048): the overlay opens in under 150 ms (ADR 0043), judged by the warm openings.</summary>
public sealed class OverlayOpenBudgetTests
{
    private static string Line(int ms) => $"open report: focus=ok; pause=Paused; open-ms={ms}; freeze-ms=20; freeze-before-show=yes";

    [Theory]
    [InlineData(new[] { 40, 60, 900 }, 60, true)]
    [InlineData(new[] { 149, 149, 149 }, 149, true)]
    [InlineData(new[] { 40, 150, 200 }, 150, false)]
    [InlineData(new[] { 100, 180 }, 140, true)]
    public void The_median_of_the_openings_is_what_counts(int[] times, int median, bool within)
    {
        var result = OverlayOpenBudget.Judge(times.Select(Line));

        result.MedianMs.ShouldBe(median);
        result.Within.ShouldBe(within);
    }

    [Fact]
    public void Lines_without_a_time_are_ignored_and_none_at_all_fails()
    {
        OverlayOpenBudget.Judge([Line(30), "open report: focus=off; open-ms=", "something else"]).MedianMs.ShouldBe(30);
        OverlayOpenBudget.Judge(["open report: focus=off"]).Within.ShouldBeFalse();
    }
}

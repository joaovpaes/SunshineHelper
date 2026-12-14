using Shouldly;
using SunshineHelper.Domain.Launcher;
using Xunit;

namespace SunshineHelper.Domain.Tests.Launcher;

public sealed class PlayniteReopenRuleTests
{
    [Theory]
    [InlineData(false, false, false, false, PlayniteReopenDecision.NoMark)]
    [InlineData(true, false, false, false, PlayniteReopenDecision.Stale)]
    [InlineData(true, true, true, false, PlayniteReopenDecision.AlreadyOpen)]
    [InlineData(true, true, true, true, PlayniteReopenDecision.AlreadyOpen)]
    [InlineData(true, true, false, true, PlayniteReopenDecision.KeepForLater)]
    [InlineData(true, true, false, false, PlayniteReopenDecision.Reopen)]
    public void DecidesWhatBecomesOfTheMark(bool mark, bool thisBoot, bool desktop, bool fullscreen, PlayniteReopenDecision expected)
    {
        PlayniteReopenRule.Decide(mark, thisBoot, desktop, fullscreen).ShouldBe(expected);
    }
}

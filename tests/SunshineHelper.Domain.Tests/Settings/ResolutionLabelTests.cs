using Shouldly;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Domain.Tests.Settings;

public sealed class ResolutionLabelTests
{
    [Theory]
    [InlineData(3840, 2160, "4K")]
    [InlineData(1920, 1080, "1080p")]
    [InlineData(1280, 800, "1280×800")]
    [InlineData(2160, 3840, "2160×3840")]
    public void The_chip_uses_the_short_name_of_the_prototype_when_there_is_one(int width, int height, string expected) =>
        ResolutionLabel.ForChip(new Resolution(width, height)).ShouldBe(expected);
}

using Shouldly;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Domain.Tests.Settings;

/// <summary>E18k: the theme the user chose in General wins; "System" (null) follows Windows.</summary>
public sealed class ThemeResolverTests
{
    [Theory]
    [InlineData(null, true, true)]
    [InlineData(null, false, false)]
    [InlineData("", true, true)]
    [InlineData("  ", false, false)]
    [InlineData("light", false, true)]
    [InlineData("light", true, true)]
    [InlineData("dark", true, false)]
    [InlineData("dark", false, false)]
    [InlineData("LIGHT", false, true)]
    [InlineData("sepia", true, true)]
    [InlineData("sepia", false, false)]
    public void Chosen_theme_wins_and_anything_else_follows_Windows(string? preference, bool windowsLight, bool expectedLight)
    {
        ThemeResolver.UsesLight(preference, windowsLight).ShouldBe(expectedLight);
    }
}

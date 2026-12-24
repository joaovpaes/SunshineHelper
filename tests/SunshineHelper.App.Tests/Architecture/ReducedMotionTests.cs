using Shouldly;
using SunshineHelper.App.Tests.Rendering;
using Xunit;

namespace SunshineHelper.App.Tests.Architecture;

/// <summary>UX3, L4 (ADR 0048): every animation of the app honours Windows' "reduce animations".</summary>
public sealed class ReducedMotionTests
{
    private static readonly string _app = Path.Combine(ReferencePictures.RepositoryRoot, "src", "SunshineHelper.App");

    private static IEnumerable<string> Sources(string pattern) =>
        Directory.EnumerateFiles(_app, pattern, SearchOption.AllDirectories)
            .Where(path => !path.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                && !path.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal));

    [Fact]
    public void A_file_that_animates_reads_ClientAreaAnimation()
    {
        var animating = Sources("*.cs").Where(path => File.ReadAllText(path).Contains("BeginAnimation(", StringComparison.Ordinal)
            || File.ReadAllText(path).Contains("new ScreenPacedMove(", StringComparison.Ordinal)).ToList();

        animating.ShouldNotBeEmpty();
        animating.Where(path => !File.ReadAllText(path).Contains("SystemParameters.ClientAreaAnimation", StringComparison.Ordinal))
            .ShouldBeEmpty();
    }

    [Fact]
    public void No_XAML_starts_a_storyboard_on_its_own()
    {
        // A storyboard in XAML cannot read the Windows setting; animate from the code-behind.
        Sources("*.xaml").Where(path => File.ReadAllText(path).Contains("<BeginStoryboard", StringComparison.Ordinal))
            .ShouldBeEmpty();
    }
}

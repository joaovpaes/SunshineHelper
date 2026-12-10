using Shouldly;
using Xunit;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>
/// E37c (ADR 0048, L2): the real overlay window draws each of its screens off screen, the same every time, and
/// matches the reference pictures (<c>tests/ui/referencias/overlay-&lt;screen&gt;-dark-&lt;dpi&gt;.png</c>; the overlay is always dark).
/// </summary>
[Collection(Sta.Collection)]
public sealed class OverlayRenderingTests
{
    public static TheoryData<string, int> Matrix()
    {
        var data = new TheoryData<string, int>();
        foreach (string screen in OverlayLayout.ScreenNames)
        {
            foreach (int dpi in new[] { 96, 144 })
            {
                data.Add(screen, dpi);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Matrix))]
    public void Every_overlay_screen_matches_its_reference_picture(string screen, int dpi)
    {
        string name = $"overlay-{screen.ToLowerInvariant()}-dark-{dpi * 100 / 96}";

        string? problem = Sta.Run(() => ReferencePictures.Compare(name, OverlayLayout.Draw(OverlayLayout.Open(screen), dpi)));

        (problem ?? string.Empty).ShouldBeEmpty();
    }

    [Fact]
    public void An_overlay_screen_draws_the_same_picture_twice_and_the_screens_differ()
    {
        // The first draw in a process loads fonts and styles lazily (the Sunrise DS faces on a cold runner), so it is
        // thrown away: the rule is that two draws of a warm screen are identical, not that a cold one is.
        var hashes = Sta.Run(() => OverlayLayout.ScreenNames.Select(s => { _ = Hash(s); return (Hash(s), Hash(s)); }).ToList());

        hashes.ShouldAllBe(pair => pair.Item1 == pair.Item2);
        hashes.Select(pair => pair.Item1).Distinct().Count().ShouldBe(hashes.Count);
    }

    private static string Hash(string screen) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(ReferencePictures.Pixels(OverlayLayout.Draw(OverlayLayout.Open(screen), 96))));
}

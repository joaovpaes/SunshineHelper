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
        var pictures = Sta.Run(() => OverlayLayout.ScreenNames.Select(s => (Screen: s, First: Draw(s), Second: Draw(s))).ToList());

        pictures.Select(p => Difference(p.Screen, p.First, p.Second)).Where(d => d is not null).ShouldBeEmpty();
        pictures.Select(p => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(p.First))).Distinct().Count().ShouldBe(pictures.Count);
    }

    private static byte[] Draw(string screen) => ReferencePictures.Pixels(OverlayLayout.Draw(OverlayLayout.Open(screen), 96));

    /// <summary>Null when the two pictures are the same byte for byte; otherwise one line saying how much and where they
    /// differ, because the hash alone does not explain a failure that only happens on the CI machine.</summary>
    private static string? Difference(string screen, byte[] first, byte[] second)
    {
        if (first.Length != second.Length)
        {
            return $"{screen}: {first.Length} and {second.Length} bytes";
        }

        const int Width = 640;
        int[] pixels = [.. Enumerable.Range(0, first.Length / 4).Where(i => !first.AsSpan(i * 4, 4).SequenceEqual(second.AsSpan(i * 4, 4)))];
        if (pixels.Length == 0)
        {
            return null;
        }

        int worst = pixels.Max(i => Enumerable.Range(i * 4, 4).Max(b => Math.Abs(first[b] - second[b])));
        return $"{screen}: {pixels.Length} of {first.Length / 4} pixels differ, worst channel {worst}, "
            + $"x {pixels.Min(i => i % Width)}-{pixels.Max(i => i % Width)}, y {pixels.Min(i => i / Width)}-{pixels.Max(i => i / Width)}";
    }
}

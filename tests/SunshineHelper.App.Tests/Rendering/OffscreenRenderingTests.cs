using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Shouldly;
using Xunit;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>
/// UX-S1 (ADR 0048): can the runner draw the app's screens off screen, the same way every time? The L2 tests of
/// E37 stand on these four answers: the fonts are there, the same screen gives the same bytes twice, the two
/// themes and the two scales (100% and 150%) really differ, and a real window of the app draws something.
/// The result and what it means for E37 are in docs/plano/ux-s1-resultado.md.
/// </summary>
[Collection(Sta.Collection)]
public sealed class OffscreenRenderingTests
{
    private const string ThemeFolder = "pack://application:,,,/SunshineHelper;component/Themes/";

    [Fact]
    public void Fonts_of_the_design_are_installed()
    {
        // Bahnschrift is the title face of Sunrise DS (E18); Segoe UI Variable is the text face the app already uses.
        Sta.Run(() =>
        {
            Installed("Bahnschrift").ShouldBeTrue("Bahnschrift is missing on this machine");
            Installed("Segoe UI").ShouldBeTrue("Segoe UI is missing on this machine");
            return 0;
        });
    }

    [Fact]
    public void The_same_screen_gives_the_same_bytes_twice()
    {
        var (first, second) = Sta.Run(() => (Hash(Render("Dark", 96)), Hash(Render("Dark", 96))));
        first.ShouldBe(second);
    }

    [Theory]
    [InlineData(96)]
    [InlineData(144)]
    public void The_two_themes_draw_different_pictures(int dpi)
    {
        var (dark, light) = Sta.Run(() => (Hash(Render("Dark", dpi)), Hash(Render("Light", dpi))));
        dark.ShouldNotBe(light);
    }

    [Fact]
    public void The_150_percent_picture_is_one_and_a_half_times_larger()
    {
        var (at100, at150) = Sta.Run(() => (Render("Dark", 96), Render("Dark", 144)));
        at150.PixelWidth.ShouldBe((int)Math.Round(at100.PixelWidth * 1.5));
        at150.PixelHeight.ShouldBe((int)Math.Round(at100.PixelHeight * 1.5));
    }

    [Fact]
    public void A_real_window_of_the_app_draws_something_without_being_shown()
    {
        // CloseGameAlertWindow needs no host: it is the smallest real window. Never shown, never in front of a game.
        var pixels = Sta.Run(() =>
        {
            Sta.EnsureApplication();
            var window = new CloseGameAlertWindow();
            var content = (FrameworkElement)window.Content;
            return Pixels(Draw(content, 96, new Size(400, 200)));
        });

        Distinct(pixels).ShouldBeGreaterThan(3, "a drawn card has a background, a line, a bar and text");
    }

    [Fact]
    public void The_waiting_for_the_controller_card_has_one_line_and_a_ring()
    {
        // I33: the same card as the close-game alert, with one line of the app's texts and the ring that counts.
        var (pixels, texts, ellipses) = Sta.Run(() =>
        {
            Sta.EnsureApplication();
            var window = new CloseGameAlertWindow();
            window.RenderControllerWait(TimeSpan.Zero);
            var content = (FrameworkElement)window.Content;
            var drawn = Pixels(Draw(content, 96, new Size(400, 120)));
            var words = new List<string>();
            Collect(content, words);
            return (drawn, words, Count<System.Windows.Shapes.Ellipse>(content));
        });

        Distinct(pixels).ShouldBeGreaterThan(3);
        texts.Count.ShouldBe(1);
        texts[0].ShouldNotStartWith("ControllerWait.");
        ellipses.ShouldBe(2, "the ring's track and its arc");
    }

    [Fact]
    public void The_controller_off_icon_is_drawn_without_the_card_or_any_text()
    {
        var (pixels, texts) = Sta.Run(() =>
        {
            Sta.EnsureApplication();
            var window = new CloseGameAlertWindow();
            window.RenderControllerWait(TimeSpan.Zero);
            window.RenderControllerOff();
            var content = (FrameworkElement)window.Content;
            var drawn = Pixels(Draw(content, 96, new Size(120, 120)));
            var words = new List<string>();
            Collect(content, words);
            return (drawn, words);
        });

        Distinct(pixels).ShouldBeGreaterThan(1);
        texts.ShouldBeEmpty();
    }

    private static int Count<T>(DependencyObject node)
        where T : DependencyObject
    {
        int found = node is T ? 1 : 0;
        foreach (object child in LogicalTreeHelper.GetChildren(node))
        {
            if (child is DependencyObject next)
            {
                found += Count<T>(next);
            }
        }

        return found;
    }

    private static void Collect(DependencyObject node, List<string> texts)
    {
        if (node is TextBlock { Text.Length: > 0 } block)
        {
            texts.Add(block.Text);
        }

        foreach (object child in LogicalTreeHelper.GetChildren(node))
        {
            if (child is DependencyObject next)
            {
                Collect(next, texts);
            }
        }
    }

    /// <summary>The real styles of the app (Text.Title, Text.Dim, Button.Primary) in a fixed frame.</summary>
    private static RenderTargetBitmap Render(string theme, int dpi)
    {
        var app = Sta.EnsureApplication();
        app.Resources.MergedDictionaries[^1] = new ResourceDictionary { Source = new Uri($"{ThemeFolder}Colors.{theme}.xaml") };

        var panel = new StackPanel { Margin = new Thickness(16), Width = 320 };
        panel.SetResourceReference(Panel.BackgroundProperty, "Brush.Window");
        panel.Children.Add(new TextBlock { Text = "Perfil · Sala 4K", Style = (Style)app.FindResource("Text.Title") });
        panel.Children.Add(new TextBlock { Text = "3840x2160 · HDR · 60 FPS", Style = (Style)app.FindResource("Text.Dim") });
        panel.Children.Add(new Button { Content = "Aplicar", Style = (Style)app.FindResource("Button.Primary"), Margin = new Thickness(0, 16, 0, 0) });
        return Draw(panel, dpi, new Size(352, 160));
    }

    private static RenderTargetBitmap Draw(FrameworkElement element, int dpi, Size size)
    {
        element.Measure(size);
        element.Arrange(new Rect(size));
        element.UpdateLayout();
        double scale = dpi / 96.0;
        var bitmap = new RenderTargetBitmap((int)(size.Width * scale), (int)(size.Height * scale), dpi, dpi, PixelFormats.Pbgra32);
        bitmap.Render(element);
        bitmap.Freeze();
        return bitmap;
    }

    private static byte[] Pixels(BitmapSource bitmap)
    {
        int stride = bitmap.PixelWidth * 4;
        var bytes = new byte[stride * bitmap.PixelHeight];
        bitmap.CopyPixels(bytes, stride, 0);
        return bytes;
    }

    private static string Hash(BitmapSource bitmap) => Convert.ToHexString(SHA256.HashData(Pixels(bitmap)));

    private static int Distinct(byte[] bgra)
    {
        var seen = new HashSet<int>();
        for (int i = 0; i + 3 < bgra.Length; i += 4)
        {
            seen.Add(BitConverter.ToInt32(bgra, i));
        }

        return seen.Count;
    }

    private static bool Installed(string family)
    {
        var typeface = new Typeface(new FontFamily(family), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        // WPF falls back to another face without a word when the family is missing; the name it ends up with tells.
        return typeface.TryGetGlyphTypeface(out var glyphs)
            && glyphs.FamilyNames.Values.Any(n => string.Equals(n, family, StringComparison.OrdinalIgnoreCase));
    }
}

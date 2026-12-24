using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.Application.Overlay;
using Xunit;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>D-OVERLAY-PISCA-ABERTURA: the overlay must not show whole before it slides in.</summary>
[Collection(Sta.Collection)]
public sealed class OverlayEntranceTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_panel_is_off_screen_before_the_window_is_first_shown(bool animates)
    {
        var (start, width) = Sta.Run(() =>
        {
            var window = OverlayLayout.Open("Home");
            window.Animates = animates;
            double atCreation = double.NaN;
            window.SourceInitialized += (_, _) => atCreation = (window.PanelBorder.RenderTransform as TranslateTransform)?.X ?? 0;
            window.Open(takeFocus: false);
            window.Close();
            return (atCreation, window.PanelBorder.Width);
        });

        // With Windows' "reduce animations" the panel is simply in its place.
        start.ShouldBe(animates ? -width : 0);
    }

    /// <summary>D-OVERLAY-PRIMEIRA-ABERTURA: the window that only gets things ready is never seen nor activated.</summary>
    [Fact]
    public void The_warm_up_window_stays_outside_every_monitor_and_closes_at_once()
    {
        var (right, active, stillVisible) = Sta.Run(() =>
        {
            var window = OverlayLayout.Open("Home");
            IOverlaySurface surface = window;
            surface.OpenOffScreen();
            double edge = window.Left + window.ActualWidth;
            bool activated = window.IsActive;
            surface.Close();
            return (edge, activated, window.IsVisible);
        });

        right.ShouldBeLessThan(SystemParameters.VirtualScreenLeft);
        active.ShouldBeFalse();
        stillVisible.ShouldBeFalse();
    }

    /// <summary>D-OVERLAY-PAUSA-QUADROS: the window is not a WPF layered window (the style WPF copies every frame for)
    /// and its background is clear.</summary>
    [Fact]
    public void Windows_mixes_the_overlay_with_the_game()
    {
        var (layered, alpha, log) = Sta.Run(() =>
        {
            Sta.UseTheme("Dark");
            Sta.UseTexts(longer: false);
            var lines = new List<string>();
            var desktop = new WindowsOverlayDesktop(lines.Add, null);
            var window = (OverlayWindow)desktop.CreateSurface(name => name ?? string.Empty, cover: null);
            var target = HwndSource.FromHwnd(window.Handle)!.CompositionTarget!;
            bool perPixel = target.UsesPerPixelOpacity;
            byte clear = target.BackgroundColor.A;
            window.Close();
            return (perPixel, clear, lines);
        });

        layered.ShouldBeFalse();
        alpha.ShouldBe((byte)0);
        log.ShouldBeEmpty();
    }

    /// <summary>PV2: with the picture of the frozen game the window is opaque, not mixed by anyone, and shows the
    /// picture under the veil.</summary>
    [Fact]
    public void With_the_picture_the_window_is_opaque_and_shows_it()
    {
        var (layered, transparent, blended, shown) = Sta.Run(() =>
        {
            Sta.UseTheme("Dark");
            Sta.UseTexts(longer: false);
            var desktop = new WindowsOverlayDesktop();
            var picture = new ScreenPicture(Picture(), 4, 4);
            var window = (OverlayWindow)desktop.CreateSurface(name => name ?? string.Empty, picture);
            var target = HwndSource.FromHwnd(window.Handle)!.CompositionTarget!;
            var result = (target.UsesPerPixelOpacity, window.AllowsTransparency, window.BlendedByWindows, ReferenceEquals(window.Picture.Source, picture.Image));
            window.Close();
            return result;
        });

        layered.ShouldBeFalse();
        transparent.ShouldBeFalse();
        blended.ShouldBeFalse();
        shown.ShouldBeTrue();
    }

    /// <summary>PV2: the window opened unseen before the game froze (administrator game) takes the picture later,
    /// as Windows mixes it.</summary>
    [Fact]
    public void The_hidden_window_takes_the_picture_later()
    {
        var (taken, shown, log) = Sta.Run(() =>
        {
            Sta.UseTheme("Dark");
            Sta.UseTexts(longer: false);
            var lines = new List<string>();
            var desktop = new WindowsOverlayDesktop(lines.Add, null);
            var window = (OverlayWindow)desktop.CreateSurface(name => name ?? string.Empty, cover: null);
            IOverlaySurface surface = window;
            surface.OpenHidden();
            var picture = new ScreenPicture(Picture(), 4, 4);
            bool took = surface.CoverWith(picture);
            bool covers = window.Covers;
            window.Close();
            return (took, covers, lines);
        });

        taken.ShouldBeTrue();
        shown.ShouldBeTrue();
        log.ShouldBeEmpty();
    }

    /// <summary>PV2: the panel still slides in over the picture, and the way out closes the window.</summary>
    [Fact]
    public void Over_the_picture_the_panel_slides_in_and_out()
    {
        var (start, width, closed) = Sta.Run(() =>
        {
            Sta.UseTheme("Dark");
            Sta.UseTexts(longer: false);
            var desktop = new WindowsOverlayDesktop();
            var window = (OverlayWindow)desktop.CreateSurface(name => name ?? string.Empty, new ScreenPicture(Picture(), 4, 4));
            window.Animates = true;
            double atCreation = double.NaN;
            window.SourceInitialized += (_, _) => atCreation = (window.PanelBorder.RenderTransform as TranslateTransform)?.X ?? 0;
            bool gone = false;
            var frame = new System.Windows.Threading.DispatcherFrame();
            window.Closed += (_, _) =>
            {
                gone = true;
                frame.Continue = false;
            };
            var limit = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            limit.Tick += (_, _) =>
            {
                limit.Stop();
                frame.Continue = false;
            };
            window.Open(takeFocus: false);
            double width = window.PanelBorder.Width;
            limit.Start();
            window.Dismiss();
            System.Windows.Threading.Dispatcher.PushFrame(frame);
            limit.Stop();
            return (atCreation, width, gone);
        });

        start.ShouldBe(-width);
        closed.ShouldBeTrue();
    }

    /// <summary>FL2 (D-FOTO-PRETA-RESOLUCAO): the screen changed resolution under a frozen game. The window takes the new
    /// screen and goes on showing the picture under the same veil, whole and in its own proportions, whether it came
    /// with the window or later.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_new_screen_keeps_the_picture_of_the_game(bool takenLater)
    {
        var (before, stays, after, width, shown, whole, corner) = Sta.Run(() =>
        {
            Sta.UseTheme("Dark");
            Sta.UseTexts(longer: false);
            var desktop = new WindowsOverlayDesktop();
            var picture = new ScreenPicture(Picture(white: true), 4, 4);
            var window = (OverlayWindow)desktop.CreateSurface(name => name ?? string.Empty, takenLater ? null : picture);
            IOverlaySurface surface = window;
            surface.OpenHidden();
            if (takenLater)
            {
                surface.CoverWith(picture);
            }

            surface.Reveal();
            var middle = new Point(0.5, 0.5);
            var seen = Seen(window, middle);
            window.Width /= 2;
            bool kept = surface.CoverBehind();
            window.UpdateLayout();
            // A square picture: whole and not stretched, it is as big as the shorter side of the screen.
            double side = Math.Min(window.ActualWidth, window.ActualHeight);
            var result = (seen, kept, Seen(window, middle), window.Width, window.Picture.RenderSize, new Size(side, side), Seen(window, new Point(0.99, 0.5)));
            window.Close();
            return result;
        });

        before.R.ShouldBeGreaterThan((byte)60, "a white picture shows through the veil");
        stays.ShouldBeTrue();
        after.ShouldBe(before);
        width.ShouldBe(SystemParameters.PrimaryScreenWidth);
        shown.Width.ShouldBe(whole.Width, 1);
        shown.Height.ShouldBe(whole.Height, 1);
        corner.A.ShouldBe((byte)255, "what is behind the window never shows beside the picture");
    }

    /// <summary>D-OVERLAY-RESOLUCAO-CONGELADO: without a picture there is nothing of the game to show, and what is behind it
    /// must not show either.</summary>
    [Fact]
    public void A_new_screen_without_the_picture_is_covered()
    {
        var (stays, veil) = Sta.Run(() =>
        {
            Sta.UseTheme("Dark");
            Sta.UseTexts(longer: false);
            var window = (OverlayWindow)new WindowsOverlayDesktop().CreateSurface(name => name ?? string.Empty, cover: null);
            IOverlaySurface surface = window;
            surface.OpenHidden();
            surface.Reveal();
            bool kept = surface.CoverBehind();
            var seen = Seen(window, new Point(0.99, 0.5));
            window.Close();
            return (kept, seen);
        });

        stays.ShouldBeFalse();
        veil.A.ShouldBe((byte)255);
    }

    /// <summary>The color drawn at a point of the window, in shares of its size.</summary>
    private static Color Seen(OverlayWindow window, Point share)
    {
        window.UpdateLayout();
        int width = (int)window.ActualWidth, height = (int)window.ActualHeight;
        var drawn = new System.Windows.Media.Imaging.RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        drawn.Render(window);
        byte[] pixel = new byte[4];
        drawn.CopyPixels(new Int32Rect((int)(width * share.X), (int)(height * share.Y), 1, 1), pixel, 4, 0);
        return Color.FromArgb(pixel[3], pixel[2], pixel[1], pixel[0]);
    }

    /// <summary>A small frozen picture, as the real one is frozen before it reaches the window.</summary>
    private static System.Windows.Media.Imaging.BitmapSource Picture(bool white = false)
    {
        byte[] pixels = new byte[4 * 4 * 4];
        Array.Fill(pixels, white ? (byte)255 : (byte)0);
        var image = System.Windows.Media.Imaging.BitmapSource.Create(4, 4, 96, 96, PixelFormats.Bgra32, null, pixels, 4 * 4);
        image.Freeze();
        return image;
    }
}

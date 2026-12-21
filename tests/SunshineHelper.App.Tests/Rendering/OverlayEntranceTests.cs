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

    /// <summary>D-OVERLAY-PAUSA-QUADROS: with <c>overlay.smoothWindow</c> the window is not a WPF layered window (the
    /// style WPF copies every frame for) and its background is clear; without it, all is as before.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Windows_mixes_the_overlay_only_with_the_switch_on(bool smooth)
    {
        var (layered, alpha, log) = Sta.Run(() =>
        {
            Sta.UseTheme("Dark");
            Sta.UseTexts(longer: false);
            var lines = new List<string>();
            var desktop = new WindowsOverlayDesktop(lines.Add, null, () => smooth);
            var window = (OverlayWindow)desktop.CreateSurface(name => name ?? string.Empty, cover: null);
            var target = HwndSource.FromHwnd(window.Handle)!.CompositionTarget!;
            bool perPixel = target.UsesPerPixelOpacity;
            byte clear = target.BackgroundColor.A;
            window.Close();
            return (perPixel, clear, lines);
        });

        layered.ShouldBe(!smooth);
        alpha.ShouldBe((byte)0);
        log.ShouldBeEmpty();
    }

    /// <summary>PV2 (<c>overlay.coverGame</c>): with the picture of the frozen game the window is opaque, not mixed by
    /// anyone, whatever <c>overlay.smoothWindow</c> says, and shows the picture under the veil.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void With_the_picture_the_window_is_opaque_and_shows_it(bool smooth)
    {
        var (layered, transparent, blended, shown) = Sta.Run(() =>
        {
            Sta.UseTheme("Dark");
            Sta.UseTexts(longer: false);
            var desktop = new WindowsOverlayDesktop(null, null, () => smooth);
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

    /// <summary>PV2: the window opened unseen before the game froze (administrator game) takes the picture later only
    /// when Windows mixes it; one mixed by WPF stays see-through and says no.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_hidden_window_takes_the_picture_later_only_when_Windows_mixes_it(bool smooth)
    {
        var (taken, shown, log) = Sta.Run(() =>
        {
            Sta.UseTheme("Dark");
            Sta.UseTexts(longer: false);
            var lines = new List<string>();
            var desktop = new WindowsOverlayDesktop(lines.Add, null, () => smooth);
            var window = (OverlayWindow)desktop.CreateSurface(name => name ?? string.Empty, cover: null);
            IOverlaySurface surface = window;
            surface.OpenHidden();
            var picture = new ScreenPicture(Picture(), 4, 4);
            bool took = surface.CoverWith(picture);
            bool covers = window.Covers;
            window.Close();
            return (took, covers, lines);
        });

        taken.ShouldBe(smooth);
        shown.ShouldBe(smooth);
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

    /// <summary>A small frozen picture, as the real one is frozen before it reaches the window.</summary>
    private static System.Windows.Media.Imaging.BitmapSource Picture()
    {
        var image = System.Windows.Media.Imaging.BitmapSource.Create(4, 4, 96, 96, PixelFormats.Bgra32, null, new byte[4 * 4 * 4], 4 * 4);
        image.Freeze();
        return image;
    }
}

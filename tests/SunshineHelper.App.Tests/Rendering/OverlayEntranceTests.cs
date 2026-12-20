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
            var window = (OverlayWindow)desktop.CreateSurface(name => name ?? string.Empty);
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
}

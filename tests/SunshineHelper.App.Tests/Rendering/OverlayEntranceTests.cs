using System.Windows.Media;
using Shouldly;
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
}

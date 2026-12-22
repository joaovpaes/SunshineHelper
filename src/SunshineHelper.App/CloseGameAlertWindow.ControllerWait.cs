using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using SunshineHelper.Infrastructure.Display;
using Path = System.Windows.Shapes.Path;

namespace SunshineHelper.App;

/// <summary>
/// The "waiting for the controller" look of the alert window (I33, addendum I33 of docs/adr/0015-overlay-pelo-controle.md):
/// first the card with one line and a ring that fills in the time the card stays; then, with no controller yet, only a
/// small "controller disconnected" icon, partly see-through and blinking slowly, with no card around it.
/// </summary>
public partial class CloseGameAlertWindow
{
    /// <summary>The blinking icon, so the blink can be stopped when it goes away.</summary>
    private UIElement? _blinking;

    /// <summary>The card: "Waiting for the controller to connect…" and a ring that fills in <paramref name="countdown"/>.</summary>
    internal void RenderControllerWait(TimeSpan countdown)
    {
        StopBlink();
        _drawn = null;
        _fill = null;
        DressCard();

        var title = new TextBlock
        {
            Text = Text("ControllerWait.Title"),
            Foreground = _text,
            FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
        };
        title.SetResourceReference(TextBlock.FontFamilyProperty, "Font.Display");
        title.SetResourceReference(TextBlock.FontSizeProperty, "FontSize.TV.Item");

        var ring = Ring(countdown);
        ring.SetResourceReference(MarginProperty, "Space.Left.4");
        DockPanel.SetDock(ring, Dock.Right);

        var row = new DockPanel();
        row.Children.Add(ring);
        row.Children.Add(title);
        Card.Child = row;
    }

    /// <summary>Only the "controller disconnected" icon, see-through and blinking slowly (still when Windows asks for
    /// fewer animations), at the same corner as the card.</summary>
    internal void RenderControllerOff()
    {
        StopBlink();
        _drawn = null;
        _fill = null;
        foreach (var property in new[] { Border.BackgroundProperty, Border.BorderThicknessProperty, Border.PaddingProperty, EffectProperty, WidthProperty })
        {
            Card.ClearValue(property);
        }

        var controller = new Path { Data = (Geometry)FindResource("Icon.Controller"), Fill = _text, Stretch = Stretch.Uniform };
        var slash = new Path
        {
            Data = (Geometry)FindResource("Icon.Slash"),
            Stroke = _text,
            StrokeThickness = (double)FindResource("Size.Progress"),
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Stretch = Stretch.Fill,
        };

        var icon = new Grid { Opacity = (double)FindResource("Opacity.Hint") };
        icon.SetResourceReference(WidthProperty, "Size.OverlayIcon");
        icon.SetResourceReference(HeightProperty, "Size.OverlayIcon");
        icon.Children.Add(controller);
        icon.Children.Add(slash);
        Card.Child = icon;

        if (SystemParameters.ClientAreaAnimation)
        {
            var blink = new DoubleAnimation((double)FindResource("Opacity.Hint"), (double)FindResource("Opacity.HintDim"), (Duration)FindResource("Motion.Pulse"))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
            };
            Timeline.SetDesiredFrameRate(blink, Math.Max(60, WindowsScreenResolutions.RefreshRate()));
            icon.BeginAnimation(OpacityProperty, blink);
            _blinking = icon;
        }
    }

    /// <summary>A track and an arc over it; the arc fills in <paramref name="countdown"/>, from the top, clockwise.</summary>
    private Grid Ring(TimeSpan countdown)
    {
        double size = (double)FindResource("Size.AlertRing");
        double thickness = (double)FindResource("Size.Progress");

        // A dash is measured in stroke widths: one dash as long as the circle, then a gap as long.
        double length = Math.PI * (size - thickness) / thickness;
        var track = new Ellipse { Stroke = Br("Brush.SurfaceRaised"), StrokeThickness = thickness };
        var arc = new Ellipse
        {
            Stroke = _accent,
            StrokeThickness = thickness,
            StrokeDashArray = [length, length],
            StrokeDashOffset = length,
            RenderTransformOrigin = new System.Windows.Point(0.5, 0.5),
            RenderTransform = new RotateTransform(-90),
        };

        var ring = new Grid { Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center };
        ring.Children.Add(track);
        ring.Children.Add(arc);

        if (!SystemParameters.ClientAreaAnimation || countdown <= TimeSpan.Zero)
        {
            arc.StrokeDashOffset = 0;
            return ring;
        }

        var fill = new DoubleAnimation(length, 0, countdown);
        Timeline.SetDesiredFrameRate(fill, Math.Max(60, WindowsScreenResolutions.RefreshRate()));
        arc.BeginAnimation(Shape.StrokeDashOffsetProperty, fill);
        return ring;
    }

    private void StopBlink()
    {
        _blinking?.BeginAnimation(OpacityProperty, null);
        _blinking = null;
    }
}

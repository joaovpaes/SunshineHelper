using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;
using SunshineHelper.Domain.Gamepad;
using Brushes = System.Windows.Media.Brushes;
using Panel = System.Windows.Controls.Panel;

namespace SunshineHelper.App;

/// <summary>Draws a combo as the Xbox controller's glyphs with "+" between them (Sunrise DS): a
/// dark round face with the letter in its color; View and Menu with their symbols; LS and RS with a
/// ring; bumpers and triggers as wider keys.</summary>
internal static class ControllerGlyphs
{
    /// <summary>With <paramref name="compact"/> the glyphs are the small size, for inside a line of text.</summary>
    public static void Show(Panel host, IEnumerable<GamepadButtons> buttons, Func<GamepadButtons, string> name, bool compact = false)
    {
        host.Children.Clear();
        foreach (var button in buttons)
        {
            if (host.Children.Count > 0)
            {
                var plus = Label("+", "Brush.TextMute", compact);
                plus.SetResourceReference(FrameworkElement.MarginProperty, compact ? "Space.Inline" : "Space.Button");
                host.Children.Add(plus);
            }

            host.Children.Add(Glyph(button, name(button), compact));
        }
    }

    private static FrameworkElement Glyph(GamepadButtons button, string name, bool compact)
    {
        FrameworkElement glyph = button switch
        {
            GamepadButtons.A => Round(compact, Label("A", "Brush.Pad.A", compact)),
            GamepadButtons.B => Round(compact, Label("B", "Brush.Pad.B", compact)),
            GamepadButtons.X => Round(compact, Label("X", "Brush.Pad.X", compact)),
            GamepadButtons.Y => Round(compact, Label("Y", "Brush.Pad.Y", compact)),
            GamepadButtons.Back => Round(compact, Symbol("Pad.View")),
            GamepadButtons.Start => Round(compact, Symbol("Pad.Menu")),
            GamepadButtons.LeftThumb => Stick("LS", compact),
            GamepadButtons.RightThumb => Stick("RS", compact),
            GamepadButtons.LeftShoulder or GamepadButtons.RightShoulder
                or GamepadButtons.LeftTrigger or GamepadButtons.RightTrigger => Bumper(name, compact),
            _ => Round(compact, Label(name[^1..], "Brush.OnAccent", compact)), // the arrow of a direction
        };
        glyph.ToolTip = name;
        return glyph;
    }

    private static Grid Round(bool compact, UIElement content)
    {
        string size = compact ? "Size.PadGlyph" : "Size.PadLarge";
        var grid = new Grid();
        grid.SetResourceReference(FrameworkElement.WidthProperty, size);
        grid.SetResourceReference(FrameworkElement.HeightProperty, size);
        var face = new Ellipse();
        face.SetResourceReference(Shape.FillProperty, "Brush.Pad.Face");
        face.SetResourceReference(Shape.StrokeProperty, "Brush.LineStrong");
        grid.Children.Add(face);
        grid.Children.Add(content);
        return grid;
    }

    private static Grid Stick(string text, bool compact)
    {
        var grid = Round(compact, Label(text, "Brush.OnAccent", compact));
        if (compact)
        {
            return grid; // the ring does not fit in the small size
        }

        var ring = new Ellipse();
        ring.SetResourceReference(FrameworkElement.WidthProperty, "Size.PadRing");
        ring.SetResourceReference(FrameworkElement.HeightProperty, "Size.PadRing");
        ring.SetResourceReference(Shape.StrokeProperty, "Brush.LineStrong");
        ring.SetResourceReference(Shape.StrokeThicknessProperty, "Line.Width");
        grid.Children.Insert(1, ring);
        return grid;
    }

    private static Border Bumper(string text, bool compact)
    {
        var key = new Border { Child = Label(text, "Brush.OnAccent", compact), VerticalAlignment = VerticalAlignment.Center };
        key.SetResourceReference(FrameworkElement.MinWidthProperty, compact ? "Size.PadGlyph" : "Size.PadLarge");
        key.SetResourceReference(FrameworkElement.HeightProperty, compact ? "Size.PadGlyph" : "Size.BumperHeight");
        key.SetResourceReference(Border.PaddingProperty, "Pad.Bumper");
        key.SetResourceReference(Border.CornerRadiusProperty, "Radius.XLarge");
        key.SetResourceReference(Border.BackgroundProperty, "Brush.Pad.Face");
        key.SetResourceReference(Border.BorderBrushProperty, "Brush.LineStrong");
        key.SetResourceReference(Border.BorderThicknessProperty, "Line.Thickness");
        return key;
    }

    private static TextBlock Label(string text, string brushKey, bool compact)
    {
        var label = new TextBlock
        {
            Text = text,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        label.SetResourceReference(TextBlock.FontFamilyProperty, "Font.Display");
        label.SetResourceReference(TextBlock.FontSizeProperty, compact ? "FontSize.Caption" : "FontSize.Body");
        label.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
        return label;
    }

    private static Viewbox Symbol(string geometryKey)
    {
        var path = new System.Windows.Shapes.Path { Fill = Brushes.Transparent };
        path.SetResourceReference(System.Windows.Shapes.Path.DataProperty, geometryKey);
        path.SetResourceReference(Shape.StrokeProperty, "Brush.OnAccent");
        path.SetResourceReference(Shape.StrokeThicknessProperty, "Line.Width");
        var canvas = new Canvas();
        canvas.SetResourceReference(FrameworkElement.WidthProperty, "Size.Icon");
        canvas.SetResourceReference(FrameworkElement.HeightProperty, "Size.Icon");
        canvas.Children.Add(path);
        var box = new Viewbox
        {
            Child = canvas,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        box.SetResourceReference(FrameworkElement.WidthProperty, "Size.NavIcon");
        box.SetResourceReference(FrameworkElement.HeightProperty, "Size.NavIcon");
        return box;
    }
}

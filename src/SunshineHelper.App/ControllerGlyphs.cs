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
    public static void Show(Panel host, IEnumerable<GamepadButtons> buttons, Func<GamepadButtons, string> name)
    {
        host.Children.Clear();
        foreach (var button in buttons)
        {
            if (host.Children.Count > 0)
            {
                var plus = Label("+", "Brush.TextMute");
                plus.SetResourceReference(FrameworkElement.MarginProperty, "Space.Button");
                host.Children.Add(plus);
            }

            host.Children.Add(Glyph(button, name(button)));
        }
    }

    private static FrameworkElement Glyph(GamepadButtons button, string name)
    {
        FrameworkElement glyph = button switch
        {
            GamepadButtons.A => Round(Label("A", "Brush.Pad.A")),
            GamepadButtons.B => Round(Label("B", "Brush.Pad.B")),
            GamepadButtons.X => Round(Label("X", "Brush.Pad.X")),
            GamepadButtons.Y => Round(Label("Y", "Brush.Pad.Y")),
            GamepadButtons.Back => Round(Symbol("Pad.View")),
            GamepadButtons.Start => Round(Symbol("Pad.Menu")),
            GamepadButtons.LeftThumb => Stick("LS"),
            GamepadButtons.RightThumb => Stick("RS"),
            GamepadButtons.LeftShoulder or GamepadButtons.RightShoulder
                or GamepadButtons.LeftTrigger or GamepadButtons.RightTrigger => Bumper(name),
            _ => Round(Label(name[^1..], "Brush.OnAccent")), // the arrow of a direction
        };
        glyph.ToolTip = name;
        return glyph;
    }

    private static Grid Round(UIElement content)
    {
        var grid = new Grid();
        grid.SetResourceReference(FrameworkElement.WidthProperty, "Size.PadLarge");
        grid.SetResourceReference(FrameworkElement.HeightProperty, "Size.PadLarge");
        var face = new Ellipse();
        face.SetResourceReference(Shape.FillProperty, "Brush.Pad.Face");
        face.SetResourceReference(Shape.StrokeProperty, "Brush.LineStrong");
        grid.Children.Add(face);
        grid.Children.Add(content);
        return grid;
    }

    private static Grid Stick(string text)
    {
        var grid = Round(Label(text, "Brush.OnAccent"));
        var ring = new Ellipse();
        ring.SetResourceReference(FrameworkElement.WidthProperty, "Size.PadRing");
        ring.SetResourceReference(FrameworkElement.HeightProperty, "Size.PadRing");
        ring.SetResourceReference(Shape.StrokeProperty, "Brush.LineStrong");
        ring.SetResourceReference(Shape.StrokeThicknessProperty, "Line.Width");
        grid.Children.Insert(1, ring);
        return grid;
    }

    private static Border Bumper(string text)
    {
        var key = new Border { Child = Label(text, "Brush.OnAccent"), VerticalAlignment = VerticalAlignment.Center };
        key.SetResourceReference(FrameworkElement.MinWidthProperty, "Size.PadLarge");
        key.SetResourceReference(FrameworkElement.HeightProperty, "Size.BumperHeight");
        key.SetResourceReference(Border.PaddingProperty, "Pad.Bumper");
        key.SetResourceReference(Border.CornerRadiusProperty, "Radius.XLarge");
        key.SetResourceReference(Border.BackgroundProperty, "Brush.Pad.Face");
        return key;
    }

    private static TextBlock Label(string text, string brushKey)
    {
        var label = new TextBlock
        {
            Text = text,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        label.SetResourceReference(TextBlock.FontFamilyProperty, "Font.Display");
        label.SetResourceReference(TextBlock.FontSizeProperty, "FontSize.Body");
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

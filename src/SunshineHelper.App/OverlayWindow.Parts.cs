using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;
using Brush = System.Windows.Media.Brush;

namespace SunshineHelper.App;

/// <summary>The pieces every tab is built from, with Sunrise DS keys only: the card of a row, the caps of the buttons, badges, icons,
/// texts and spaces.</summary>
public partial class OverlayWindow
{
    /// <summary>Marks a row card the controller moves over (the tests find the rows by it).</summary>
    internal const string RowTag = "overlay-row";

    /// <summary>The text sizes of the overlay (TV scale of the design system).</summary>
    private enum FS
    {
        Body,
        Item,
        Title,
    }

    /// <summary>A row the controller moves over: an icon tile and the content; the one selected has the focus outline.</summary>
    private Border RowCard(UIElement content, bool selected, bool available, string? icon = null, bool danger = false)
    {
        var grid = new Grid();
        if (icon is not null)
        {
            var tile = new Border
            {
                Background = selected ? (danger ? _danger : Br("Brush.Accent")) : _raised,
                CornerRadius = Rad("Radius.Small"),
                Margin = (Thickness)FindResource("Space.Right.3"),
                VerticalAlignment = System.Windows.VerticalAlignment.Center,
                Child = Glyph(icon, selected ? Br("Brush.OnAccent") : danger ? _danger : _dim, "Size.Icon"),
            };
            tile.SetResourceReference(WidthProperty, "Size.Tile");
            tile.SetResourceReference(HeightProperty, "Size.Tile");
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.Children.Add(tile);
        }

        grid.ColumnDefinitions.Add(new ColumnDefinition());
        if (content is FrameworkElement element)
        {
            element.VerticalAlignment = System.Windows.VerticalAlignment.Center;
        }

        Grid.SetColumn(content, icon is null ? 0 : 1);
        grid.Children.Add(content);

        return new Border
        {
            Tag = RowTag,
            Margin = Mar(24, 0, 24, 8),
            Padding = Mar(16, 12, 16, 12),
            Background = selected ? _raised : _surface,
            BorderBrush = selected ? Br("Brush.Focus") : _surface,
            BorderThickness = (Thickness)FindResource("Focus.Thickness"),
            CornerRadius = Rad("Radius.Large"),
            Opacity = available ? 1 : 0.45,
            Child = grid,
        };
    }

    /// <summary>A button cap (a dark round face with the letter in the color of the real button) and what it does.</summary>
    private StackPanel Hint(string cap, Brush color, string label)
    {
        var row = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = Mar(0, 0, 16, 8) };
        row.Children.Add(PadCap(cap, color, Mar(0, 0, 8, 0)));
        row.Children.Add(Block(label, FS.Body, _dim));
        row.Children[1].SetValue(VerticalAlignmentProperty, System.Windows.VerticalAlignment.Center);
        return row;
    }

    private Border PadCap(string cap, Brush color, Thickness margin)
    {
        Brush letter = cap switch
        {
            "A" => Br("Brush.Pad.A"),
            "B" => Br("Brush.Pad.B"),
            "X" => Br("Brush.Pad.X"),
            "Y" => Br("Brush.Pad.Y"),
            _ => color,
        };

        var face = new Border
        {
            Background = Br("Brush.Pad.Face"),
            BorderBrush = Br("Brush.LineStrong"),
            BorderThickness = (Thickness)FindResource("Line.Thickness"),
            CornerRadius = Rad("Radius.Pill"),
            Margin = margin,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = cap,
                Foreground = letter,
                FontWeight = FontWeights.Bold,
                FontSize = Size(FS.Body),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = System.Windows.VerticalAlignment.Center,
            },
        };
        face.SetResourceReference(MinWidthProperty, "Size.PadGlyph");
        face.SetResourceReference(HeightProperty, "Size.PadGlyph");
        return face;
    }

    private Border Badge(string text, Brush color, Thickness margin) => new()
    {
        Margin = margin,
        Padding = (Thickness)FindResource("Pad.Chip"),
        Height = (double)FindResource("Size.Chip"),
        CornerRadius = Rad("Radius.Small"),
        Background = TintOf(color),
        VerticalAlignment = System.Windows.VerticalAlignment.Center,
        Child = Center(Block(text, FS.Body, color, bold: true)),
    };

    private Brush TintOf(Brush color) =>
        color == _ok ? Br("Brush.OkTint")
        : color == _warn ? Br("Brush.WarnTint")
        : color == _danger ? Br("Brush.DangerTint")
        : color == _info ? Br("Brush.InfoTint")
        : color == _accent ? Br("Brush.AccentTint")
        : _raised;

    private TextBlock Arrow(string glyph, bool enabled)
    {
        var arrow = Block(glyph, FS.Title, _dim);
        arrow.Opacity = enabled ? 1 : 0.2;
        arrow.VerticalAlignment = System.Windows.VerticalAlignment.Center;
        return arrow;
    }

    /// <summary>A Fluent icon from the table of the design system, in the size of <paramref name="sizeKey"/>.</summary>
    private Path Glyph(string key, Brush fill, string sizeKey)
    {
        var path = new Path
        {
            Data = (System.Windows.Media.Geometry)FindResource(key),
            Fill = fill,
            Stretch = System.Windows.Media.Stretch.Uniform,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
        };
        path.SetResourceReference(WidthProperty, sizeKey);
        path.SetResourceReference(HeightProperty, sizeKey);
        return path;
    }

    private TextBlock Block(string text, FS size, Brush color, bool bold = false, Thickness? margin = null) => new()
    {
        Text = text,
        FontSize = Size(size),
        Foreground = color,
        FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
        TextWrapping = TextWrapping.Wrap,
        Margin = margin ?? new Thickness(0),
    };

    private static TextBlock Center(TextBlock block)
    {
        block.VerticalAlignment = System.Windows.VerticalAlignment.Center;
        return block;
    }

    private string Text(string key) => TryFindResource(key) as string ?? key;

    /// <summary>A text with its <c>{0}</c> filled in.</summary>
    private string Fill(string key, string value) =>
        Text(key).Replace("{0}", value, StringComparison.Ordinal);

    /// <summary>A brush of the dark colors of this window.</summary>
    private Brush Br(string key) => (Brush)FindResource(key);

    private CornerRadius Rad(string key) => (CornerRadius)FindResource(key);

    private double Size(FS size) => (double)FindResource(size switch
    {
        FS.Body => "FontSize.TV.Body",
        FS.Item => "FontSize.TV.Item",
        _ => "FontSize.TV.Title",
    });

    /// <summary>The step of the 4 px grid nearest to <paramref name="px"/>, taken from the Space keys.</summary>
    private double Sp(double px)
    {
        int[] steps = [1, 2, 3, 4, 5, 6, 8, 10, 12, 16];
        int nearest = steps.OrderBy(step => Math.Abs(step * 4 - px)).First();
        return px <= 0 ? 0 : (double)FindResource("Space." + nearest.ToString(CultureInfo.InvariantCulture));
    }

    private Thickness Mar(double left, double top, double right, double bottom) => new(Sp(left), Sp(top), Sp(right), Sp(bottom));
}

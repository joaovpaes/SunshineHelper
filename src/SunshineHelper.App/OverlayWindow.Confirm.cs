using System.Windows;
using System.Windows.Controls;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Gamepad;
using Brush = System.Windows.Media.Brush;

namespace SunshineHelper.App;

/// <summary>The question in the middle of the screen: which one is up, and the card they all share.</summary>
public partial class OverlayWindow
{
    private void RenderConfirm(OverlayModel model)
    {
        if (RenderWindowsConfirm(model) || RenderSaveConfirm(model) || RenderNewProfileConfirm(model))
        {
            return;
        }

        if (model.ConfirmingCloseGame)
        {
            ShowConfirm("Icon.Power", Br("Brush.DangerTint"), _danger, Text("Overlay.CloseGame.Confirm.Title"), Text("Overlay.CloseGame.Confirm.Text"), null, Text("Overlay.CloseGame.Confirm.Ok"), Text("Overlay.Confirm.Cancel"));
            return;
        }

        if (model.ConfirmingEndSession)
        {
            ShowConfirm("Icon.Tv", Br("Brush.DangerTint"), _danger, Text("Overlay.EndSession.Confirm.Title"), Text("Overlay.EndSession.Confirm.Text"), null, Text("Overlay.EndSession.Confirm.Ok"), Text("Overlay.Confirm.Cancel"));
            return;
        }

        if (model.ConfirmingDesktopMode)
        {
            ShowConfirm("Icon.DesktopTower", Br("Brush.OkTint"), _ok, Text("Overlay.DesktopMode.Confirm.Title"), null, DesktopModeBody(), Text("Overlay.DesktopMode.Confirm.Ok"), Text("Overlay.Confirm.Cancel"));
            return;
        }

        ConfirmLayer.Visibility = model.Confirming ? Visibility.Visible : Visibility.Collapsed;
        if (!model.Confirming)
        {
            return;
        }

        ShowConfirm("Icon.History", Br("Brush.WarnTint"), _warn, Text("Overlay.Confirm.Title"), Text("Overlay.Confirm.Text"), null, Text("Overlay.Confirm.Ok"), Text("Overlay.Confirm.Cancel"));
    }

    /// <summary>What the desktop mode is for, and how to turn on Moonlight's mouse: from then on the controller no longer reaches the
    /// PC, so this is the last moment to say it (CE5, ADR 0070).</summary>
    private StackPanel DesktopModeBody()
    {
        var title = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
        title.Children.Add(Glyph("Icon.Cursor", _text, "Size.NavIcon"));
        title.Children.Add(Block(Text("Overlay.DesktopMode.Mouse.Title"), FS.Item, _text, bold: true, margin: Mar(8, 0, 0, 0)));

        var mouse = new StackPanel();
        mouse.Children.Add(title);
        mouse.Children.Add(KeysLine("Overlay.DesktopMode.Mouse.Xbox", "Overlay.DesktopMode.Mouse.XboxEnd", GamepadButtons.Back, GamepadButtons.Start));
        mouse.Children.Add(KeysLine("Overlay.DesktopMode.Mouse.Others", "Overlay.DesktopMode.Mouse.OthersEnd", GamepadButtons.Start));

        var body = new StackPanel();
        body.SetResourceReference(WidthProperty, "Size.Modal");
        body.Children.Add(Block(Text("Overlay.DesktopMode.Confirm.Text"), FS.Body, _dim, margin: Mar(0, 8, 0, 16)));
        body.Children.Add(new Border { Background = _raised, CornerRadius = Rad("Radius.Small"), Padding = Mar(20, 16, 20, 16), Child = mouse });
        return body;
    }

    /// <summary>A line of text with the controller's buttons in the middle; it wraps around them, never inside.</summary>
    private WrapPanel KeysLine(string before, string after, params GamepadButtons[] buttons)
    {
        var keys = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        keys.SetResourceReference(MarginProperty, "Space.Inline");
        ControllerGlyphs.Show(keys, buttons, button => Text("Button." + button), compact: true);

        var line = new WrapPanel { Margin = Mar(0, 8, 0, 0) };
        line.Children.Add(Center(Block(Text(before), FS.Body, _dim)));
        line.Children.Add(keys);
        line.Children.Add(Center(Block(Text(after), FS.Body, _dim)));
        return line;
    }

    /// <summary>The question in the middle of the screen: an icon tile, the title and the text, then A (focused) and B.</summary>
    private void ShowConfirm(string icon, Brush tint, Brush tone, string title, string? text, UIElement? body, string confirm, string cancel)
    {
        var tile = new Border
        {
            Background = tint,
            CornerRadius = Rad("Radius.Small"),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
            Child = Glyph(icon, tone, "Size.Icon"),
        };
        tile.SetResourceReference(WidthProperty, "Size.Tile");
        tile.SetResourceReference(HeightProperty, "Size.Tile");

        var heading = Block(title, FS.Title, _text, bold: true, margin: Mar(0, 16, 0, 0));
        heading.FontFamily = (System.Windows.Media.FontFamily)FindResource("Font.Display");

        var card = new StackPanel();
        card.Children.Add(tile);
        card.Children.Add(heading);
        if (body is not null)
        {
            card.Children.Add(body);
        }

        if (text is { Length: > 0 })
        {
            card.Children.Add(Block(text, FS.Body, _dim, margin: Mar(0, 8, 0, 0)));
        }

        var buttons = new Grid { Margin = Mar(0, 24, 0, 0) };
        buttons.ColumnDefinitions.Add(new ColumnDefinition());
        buttons.ColumnDefinitions.Add(new ColumnDefinition());
        var first = ConfirmButton("A", confirm, focused: true);
        var second = ConfirmButton("B", cancel, focused: false);
        Grid.SetColumn(second, 1);
        buttons.Children.Add(first);
        buttons.Children.Add(second);
        card.Children.Add(buttons);

        ConfirmCard.Background = _surface;
        ConfirmCard.BorderBrush = Br("Brush.LineStrong");
        ConfirmCard.BorderThickness = (Thickness)FindResource("Line.Thickness");
        ConfirmCard.CornerRadius = Rad("Radius.XLarge");
        ConfirmCard.Padding = Mar(32, 32, 32, 32);
        ConfirmCard.Effect = (System.Windows.Media.Effects.Effect)FindResource("Shadow.3");
        ConfirmCard.Child = card;
        ConfirmLayer.Visibility = Visibility.Visible;
    }

    private Border ConfirmButton(string cap, string label, bool focused)
    {
        var row = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, HorizontalAlignment = System.Windows.HorizontalAlignment.Center };
        row.Children.Add(PadCap(cap, _dim, Mar(0, 0, 8, 0)));
        row.Children.Add(Block(label, FS.Item, _text, bold: true));

        var button = new Border
        {
            Margin = Mar(0, 0, 8, 0),
            Padding = Mar(16, 12, 16, 12),
            Background = focused ? _raised : _surface,
            BorderBrush = focused ? Br("Brush.Focus") : _surface,
            BorderThickness = (Thickness)FindResource("Focus.Thickness"),
            CornerRadius = Rad("Radius.Large"),
            Child = row,
        };
        return button;
    }
}

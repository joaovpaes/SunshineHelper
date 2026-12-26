using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Infrastructure.Display;
using Brush = System.Windows.Media.Brush;
using Orientation = System.Windows.Controls.Orientation;
using Path = System.Windows.Shapes.Path;

namespace SunshineHelper.App;

/// <summary>
/// The alert shown at the top right while the close-game combo is held (screen 33 of the prototype,
/// docs/adr/0016-fechar-jogo-pelo-controle.md): an icon tile and the game's name, a bar up to the hold
/// time, a hint with the glyphs of the combo and, afterwards, how the round ended. Always dark, like the
/// overlay. It must not disturb the game, so it is never activated (<c>ShowActivated="False"</c>) and the
/// mouse does nothing to it: a click neither gives it the focus (<c>WM_MOUSEACTIVATE</c> answers "do not
/// activate") nor is taken as a click on it (<c>WM_NCHITTEST</c> answers "transparent"). Drawn from a
/// <see cref="CloseGameAlertView"/>; the rules of what to show are in <see cref="CloseGameAlertModel"/>. The same card also
/// says "waiting for the controller" at the start of a stream (I33, CloseGameAlertWindow.ControllerWait.cs). Read on a phone
/// and from the sofa, over whatever is there: opaque, with the overlay's text sizes (PV9, addendum of ADR 0016).
/// A window for each time the card shows: one that is only hidden keeps its last picture, and Windows shows it until the new one
/// is drawn, with the name of the game closed before (D-CARTAO-FECHAR-NOME-ANTIGO).
/// </summary>
public partial class CloseGameAlertWindow : Window
{
    private const double BaseHeight = 1080;
    private const double EdgeMargin = 24;

    private const int WmNcHitTest = 0x0084;
    private const int WmMouseActivate = 0x0021;
    private const int MaNoActivate = 3;
    private const int HtTransparent = -1;

    private readonly double _scale;
    private readonly Brush _text;
    private readonly Brush _dim;
    private readonly Brush _accent;
    private readonly Brush _ok;
    private readonly Brush _warn;
    private readonly Brush _danger;

    /// <summary>What the card shows now, without the parts that change with time.</summary>
    private CloseGameAlertView? _drawn;

    private ScaleTransform? _fill;

    public CloseGameAlertWindow()
    {
        InitializeComponent();

        // Always dark: this window carries its own copy of the dark colors, over whatever theme the app has.
        const string Theme = "Dark";
        Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/SunshineHelper;component/Themes/Colors.{Theme}.xaml"),
        });
        _text = Br("Brush.Text");
        _dim = Br("Brush.TextDim");
        _accent = Br("Brush.Accent");
        _ok = Br("Brush.Ok");
        _warn = Br("Brush.Warn");
        _danger = Br("Brush.Danger");

        FontFamily = (System.Windows.Media.FontFamily)FindResource("Font.Text");
        DressCard();

        // Designed for a 1080p-high screen; a smaller or bigger screen scales it.
        _scale = Math.Clamp(SystemParameters.PrimaryScreenHeight / BaseHeight, 0.6, 2.5);
        Card.LayoutTransform = new ScaleTransform(_scale, _scale);
        Top = EdgeMargin * _scale;
        SizeChanged += (_, _) => Left = SystemParameters.PrimaryScreenWidth - ActualWidth - (EdgeMargin * _scale);
    }

    /// <summary>Shows the window without activating it (a no-op if it is already open).</summary>
    internal void Open()
    {
        if (!IsVisible)
        {
            Show();
        }
    }

    /// <summary>The blink has no end of its own.</summary>
    protected override void OnClosed(EventArgs e)
    {
        StopBlink();
        base.OnClosed(e);
    }

    /// <summary>Draws <paramref name="view"/>. The card is only built again when what it says changes:
    /// the bar moves by itself, at the refresh rate of the screen.</summary>
    internal void Render(CloseGameAlertView view)
    {
        var content = view with { Progress = 0, Remaining = default };
        if (content == _drawn)
        {
            // With "reduce animations" on there is no animation: the bar follows each reading.
            if (!SystemParameters.ClientAreaAnimation && view.Kind == CloseGameAlertKind.Holding && _fill is not null)
            {
                _fill.ScaleX = Math.Clamp(view.Progress, 0, 1);
            }

            return;
        }

        _drawn = content;
        _fill = null;
        StopBlink();
        DressCard();
        string name = view.GameName ?? Text("CloseAlert.Game.Unknown");

        switch (view.Kind)
        {
            case CloseGameAlertKind.Holding:
                Draw(Format("CloseAlert.Title.Holding", name), _text, "Brush.DangerTint", _danger, view.Progress, HoldingHint(view.Combo));
                Grow(view.Remaining);
                break;
            case CloseGameAlertKind.Working:
                Draw(Format("CloseAlert.Title.Working", name), _text, "Brush.DangerTint", _danger, 1, TextHint(Text("CloseAlert.Hint.Working")));
                break;
            case CloseGameAlertKind.Cancelled:
                Draw(Text("CloseAlert.Cancelled"), _dim, "Brush.SurfaceRaised", _dim, null, TextHint(Format("CloseAlert.Cancelled.Hint", name)));
                break;
            case CloseGameAlertKind.Result:
                RenderResult(view.Result, name, view.FromOverlay);
                break;
            case CloseGameAlertKind.EndingSession:
                Draw(Text("EndAlert.Working"), _text, "Brush.DangerTint", _danger, 1, TextHint(Text("EndAlert.Working.Hint")));
                break;
            case CloseGameAlertKind.EndSessionStopped:
                RenderEndSession(view.EndSession, name);
                break;
        }

        // The curtain stays up while the game is still closing and came after this card: what asks for a second hold
        // has to be read over it (D-CORTINA-FECHAR-DEMORADO). Setting Topmost again raises without activating.
        if (view.Kind == CloseGameAlertKind.EndSessionStopped
            || (view.Kind == CloseGameAlertKind.Result && view.Result == CloseGameResult.AwaitingConfirmation))
        {
            Topmost = false;
            Topmost = true;
        }
    }

    /// <summary>The card's background, line, corners, padding, shadow and width (the controller's icon takes them off).</summary>
    private void DressCard()
    {
        // Opaque: this window does not blur what is behind it, so Playnite's clock showed through the text (PV9).
        Card.Background = Br("Brush.Surface");
        Card.BorderBrush = Br("Brush.Line");
        Card.BorderThickness = (Thickness)FindResource("Line.Thickness");
        Card.CornerRadius = (CornerRadius)FindResource("Radius.XLarge");
        Card.Padding = (Thickness)FindResource("Pad.Tile");
        Card.Effect = (System.Windows.Media.Effects.Effect)FindResource("Shadow.2");
        Card.SetResourceReference(WidthProperty, "Size.Alert");
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        (PresentationSource.FromVisual(this) as HwndSource)?.AddHook(WndProc);
    }

    private static nint WndProc(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        switch (message)
        {
            case WmMouseActivate:
                handled = true;
                return MaNoActivate;
            case WmNcHitTest:
                handled = true;
                return HtTransparent;
            default:
                return 0;
        }
    }

    private void RenderResult(CloseGameResult result, string name, bool fromOverlay)
    {
        switch (result)
        {
            case CloseGameResult.Closed:
                Result(Format("CloseAlert.Closed", name), null, _ok, "Brush.OkTint");
                break;
            case CloseGameResult.Forced:
                Result(Format("CloseAlert.Forced", name), null, _ok, "Brush.OkTint");
                break;
            case CloseGameResult.AwaitingConfirmation:
                Result(Format("CloseAlert.Awaiting", name), Text(fromOverlay ? "CloseAlert.Awaiting.Overlay.Hint" : "CloseAlert.Awaiting.Hint"), _warn, "Brush.WarnTint");
                break;
            case CloseGameResult.Protected:
                Result(Format("CloseAlert.Protected", name), Text("CloseAlert.Protected.Hint"), _warn, "Brush.WarnTint");
                break;
            case CloseGameResult.AmbiguousTarget:
                Result(Text("CloseAlert.Ambiguous"), Text("CloseAlert.Ambiguous.Hint"), _warn, "Brush.WarnTint");
                break;
            case CloseGameResult.NoTarget:
                Result(Text("CloseAlert.NoTarget"), Text("CloseAlert.NoTarget.Hint"), _warn, "Brush.WarnTint");
                break;
            case CloseGameResult.NoSession:
                Result(Text("CloseAlert.NoSession"), Text("CloseAlert.NoSession.Hint"), _warn, "Brush.WarnTint");
                break;
            case CloseGameResult.Busy:
                Result(Text("CloseAlert.Busy"), Text("CloseAlert.Busy.Hint"), _warn, "Brush.WarnTint");
                break;
            case CloseGameResult.ForceFailed:
                Result(Format("CloseAlert.ForceFailed", name), Text("CloseAlert.ForceFailed.Hint"), _danger, "Brush.DangerTint");
                break;
            default:
                // Not inspectable or access denied: both mean "runs as administrator".
                Result(Format("CloseAlert.NoPermission", name), Text("CloseAlert.NoPermission.Hint"), _danger, "Brush.DangerTint");
                break;
        }
    }

    /// <summary>Why "End session" stopped (ADR 0068): the stream goes on, and what to do.</summary>
    private void RenderEndSession(EndSessionResult result, string name)
    {
        (string title, string hint) = result switch
        {
            EndSessionResult.GameStillOpen => (Format("CloseAlert.Awaiting", name), "EndAlert.Game.Hint"),
            EndSessionResult.GameNeedsAdministrator => (Format("CloseAlert.NoPermission", name), "EndAlert.Admin.Hint"),
            EndSessionResult.AmbiguousGame => (Text("CloseAlert.Ambiguous"), "EndAlert.Ambiguous.Hint"),
            EndSessionResult.Busy => (Text("EndAlert.Busy"), "CloseAlert.Busy.Hint"),
            _ => (Text("EndAlert.Playnite"), "EndAlert.Playnite.Hint"),
        };
        Result(title, Text(hint), _warn, "Brush.WarnTint");
    }

    private void Result(string title, string? hint, Brush tone, string tintKey) =>
        Draw(title, tone, tintKey, tone, null, hint is null ? null : TextHint(hint));

    /// <summary>
    /// Builds the card: the icon tile and the title on one line, the bar (when <paramref name="progress"/>
    /// is not null) and the hint. Cheap enough to redo 20 times a second, and only while it is on screen.
    /// </summary>
    private void Draw(string title, Brush titleColor, string tintKey, Brush iconColor, double? progress, UIElement? hint)
    {
        var heading = new TextBlock
        {
            Text = title,
            Foreground = titleColor,
            FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
        };
        heading.SetResourceReference(TextBlock.FontFamilyProperty, "Font.Display");
        heading.SetResourceReference(TextBlock.FontSizeProperty, "FontSize.TV.Item");
        heading.SetResourceReference(MarginProperty, "Space.Left.4");

        var tile = new Border
        {
            Background = Br(tintKey),
            CornerRadius = (CornerRadius)FindResource("Radius.Small"),
            Padding = new Thickness((double)FindResource("Space.2")),
            VerticalAlignment = VerticalAlignment.Center,
            Child = Icon("Icon.Power", iconColor),
        };

        // The title takes the rest of the line and wraps: a long game name must not run past the card.
        var head = new DockPanel();
        DockPanel.SetDock(tile, Dock.Left);
        head.Children.Add(tile);
        head.Children.Add(heading);

        var card = new StackPanel();
        card.Children.Add(head);

        if (progress is double p)
        {
            card.Children.Add(Bar(Math.Clamp(p, 0, 1)));
        }

        if (hint is not null)
        {
            card.Children.Add(hint);
        }

        Card.Child = card;
    }

    /// <summary>The bar: a track and a green fill, scaled from the left so no pixel width is needed.</summary>
    private Grid Bar(double progress)
    {
        var bar = new Grid();
        bar.SetResourceReference(MarginProperty, "Space.Top.4");
        bar.SetResourceReference(HeightProperty, "Size.AlertBar");

        var track = new Border { Background = Br("Brush.SurfaceRaised"), CornerRadius = (CornerRadius)FindResource("Radius.Small") };
        _fill = new ScaleTransform(progress, 1);
        var fill = new Border { Background = _accent, CornerRadius = (CornerRadius)FindResource("Radius.Small"), RenderTransform = _fill };
        bar.Children.Add(track);
        bar.Children.Add(fill);
        return bar;
    }

    /// <summary>Fills the rest of the bar in the time the hold still takes.</summary>
    private void Grow(TimeSpan remaining)
    {
        if (_fill is null || remaining <= TimeSpan.Zero || !SystemParameters.ClientAreaAnimation)
        {
            return;
        }

        var grow = new DoubleAnimation(1, remaining);
        Timeline.SetDesiredFrameRate(grow, Math.Max(60, WindowsScreenResolutions.RefreshRate()));
        _fill.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
    }

    /// <summary>"Keep holding [View] + [Y] · let go to cancel", as on screen 33.</summary>
    private UIElement HoldingHint(GamepadButtons combo)
    {
        if (combo == GamepadButtons.None)
        {
            return TextHint(Text("CloseAlert.Hint.HoldingPlain"));
        }

        var glyphs = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        glyphs.SetResourceReference(MarginProperty, "Space.Inline");
        ControllerGlyphs.Show(glyphs, ComboCheck.Split(combo), button => Text("Button." + button), compact: true);

        // Wraps between the groups, never inside one: a combo of three or four buttons does not fit on one line.
        var row = new WrapPanel();
        row.SetResourceReference(MarginProperty, "Space.Top.4");
        row.Children.Add(Caption(Text("CloseAlert.Hint.Holding")));
        row.Children.Add(glyphs);
        row.Children.Add(Caption(Text("CloseAlert.Hint.HoldingEnd")));
        return row;
    }

    private TextBlock TextHint(string text)
    {
        var block = Caption(text);
        block.TextWrapping = TextWrapping.Wrap;
        block.SetResourceReference(MarginProperty, "Space.Top.4");
        return block;
    }

    private TextBlock Caption(string text)
    {
        var block = new TextBlock { Text = text, Foreground = _dim, VerticalAlignment = VerticalAlignment.Center };
        block.SetResourceReference(TextBlock.FontSizeProperty, "FontSize.TV.Body");
        return block;
    }

    private new Path Icon(string key, Brush fill)
    {
        var path = new Path
        {
            Data = (Geometry)FindResource(key),
            Fill = fill,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        path.SetResourceReference(WidthProperty, "Size.Icon");
        path.SetResourceReference(HeightProperty, "Size.Icon");
        return path;
    }

    private Brush Br(string key) => (Brush)FindResource(key);

    private string Text(string key) => TryFindResource(key) as string ?? key;

    private string Format(string key, string name) => string.Format(CultureInfo.CurrentCulture, Text(key), name);
}

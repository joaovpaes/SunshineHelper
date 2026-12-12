using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Domain.Transitions;
using SunshineHelper.Infrastructure.Display;
using SunshineHelper.Infrastructure.Transitions;
using Orientation = System.Windows.Controls.Orientation;
using Path = System.Windows.Shapes.Path;

namespace SunshineHelper.App;

/// <summary>
/// The transition curtain (E23, docs/adr/0034-transicoes-sem-windows.md): a full-screen cover while the stream connects and
/// while a game starts or closes. It never takes the focus and the mouse goes through it; Windows fades it as a whole. It only
/// draws a <see cref="CurtainView"/>: when to show and hide it is decided by <see cref="CurtainRule"/>.
/// </summary>
public partial class CurtainWindow : Window
{
    /// <summary>The height of the screen as the prototype draws it (1240 × 697): the design scales from it to the real one.</summary>
    private const double DesignHeight = 697;
    private const int WmStyleChanging = 0x007C;
    private const int WmDisplayChange = 0x007E;

    private static readonly TimeSpan _segmentLoop = TimeSpan.FromSeconds(1.4);
    private static readonly TimeSpan _spinLoop = TimeSpan.FromSeconds(1);

    private static readonly DependencyProperty _fadeProperty = DependencyProperty.Register(
        "Fade",
        typeof(double),
        typeof(CurtainWindow),
        new PropertyMetadata(0.0, static (sender, e) => ((CurtainWindow)sender).ApplyFade((double)e.NewValue)));

    private nint _handle;
    private RotateTransform? _spinner;
    private bool _open;
    private int _frameRate = 60;

    public CurtainWindow() => InitializeComponent();

    /// <summary>Creates the window's handle with its styles, without showing it.</summary>
    internal nint PrepareHandle()
    {
        if (_handle != 0)
        {
            return _handle;
        }

        nint handle = new WindowInteropHelper(this).EnsureHandle();
        HwndSource.FromHwnd(handle)?.AddHook(WndProc);
        ClickThroughWindow.Apply(handle);
        ClickThroughWindow.SetAlpha(handle, 0);
        return _handle = handle;
    }

    /// <summary>Fades the curtain in over the primary screen (a no-op if it is already up). <paramref name="atOnce"/>
    /// skips the fade: a game can be gone before the fade ends.</summary>
    internal void Open(bool atOnce = false)
    {
        if (_open)
        {
            return;
        }

        _open = true;
        PrepareHandle();
        Fit();

        // Fluid on fast screens: the animations follow the screen's refresh rate, and only while the curtain is up.
        _frameRate = Math.Max(60, WindowsScreenResolutions.RefreshRate());
        Show();
        Animate(true);
        FadeTo(1, null, atOnce);
    }

    /// <summary>Fades the curtain out and hides it; the window is kept for the next time.</summary>
    internal void Dismiss()
    {
        if (!_open)
        {
            return;
        }

        _open = false;
        FadeTo(0, () =>
        {
            if (!_open)
            {
                Animate(false);
                Hide();
            }
        });
    }

    /// <summary>Draws <paramref name="view"/>.</summary>
    internal void Render(CurtainView view)
    {
        string game = view.Game ?? Text("Curtain.Game.Unknown");
        BrandText.Text = Format("Curtain.Brand", view.Device);

        (string eyebrow, string heading, string lead) = view.Kind switch
        {
            CurtainKind.Connect => (Format("Curtain.Connect.Eyebrow", view.Device), Format("Curtain.Connect.Title", view.Device), Format("Curtain.Connect.Lead", view.Profile ?? string.Empty)),
            CurtainKind.Launch => (view.Source ?? "Playnite", Format("Curtain.Launch.Title", game), Text("Curtain.Launch.Lead")),
            CurtainKind.Close or CurtainKind.GameEnded => (game, Format("Curtain.Close.Title", game), Text("Curtain.Close.Lead")),
            _ => ("Playnite", Text("Curtain.Back.Title"), Text("Curtain.Launch.Lead")),
        };
        Eyebrow.Text = eyebrow.ToUpper(CultureInfo.CurrentUICulture);
        Heading.Text = heading;
        Lead.Text = lead;

        RenderCover(view, game);
        RenderAttention(view);

        _spinner = null;
        Steps.Children.Clear();
        foreach (CurtainStepView step in view.Steps)
        {
            Steps.Children.Add(Row(step));
        }

        if (_open)
        {
            Animate(true);
        }
    }

    private void RenderAttention(CurtainView view)
    {
        Attention.Visibility = view.Attention is null ? Visibility.Collapsed : Visibility.Visible;
        if (view.Attention is not { } launcher)
        {
            return;
        }

        // The name comes with its article ("a Steam"), so it opens the title with a capital.
        string name = Text("Curtain.Launcher." + launcher);
        string title = Format("Curtain.Attention.Title", name);
        AttentionTitle.Text = string.Concat(title[..1].ToUpper(CultureInfo.CurrentUICulture), title.AsSpan(1));
        AttentionLead.Text = Text(view.Kind == CurtainKind.Launch ? "Curtain.Attention.Lead.Launch" : "Curtain.Attention.Lead");
        ShowText.Text = Format("Curtain.Attention.Show", name);
        WaitText.Text = Text("Curtain.Attention.Wait");
        ControllerGlyphs.Show(ShowKey, [GamepadButtons.A], _ => Text("Button.A"), compact: true);
        ControllerGlyphs.Show(WaitKey, [GamepadButtons.B], _ => Text("Button.B"), compact: true);
    }

    /// <summary>The theme's drawing for one of the profile's card icons.</summary>
    internal static string IconKey(string? iconId) => iconId switch
    {
        "phone" => "Icon.Phone",
        "laptop" => "Icon.Laptop",
        "pc" => "Icon.DesktopTower",
        "controller" => "Icon.Controller",
        "monitor" => "Icon.Monitor",
        _ => "Icon.Tv",
    };

    /// <summary>The device's card when connecting (the profile's icon over its colour, or its picture). For a game: Playnite's cover, or the
    /// program's icon or the initials over a colour of the name.</summary>
    private void RenderCover(CurtainView view, string game)
    {
        bool device = view.Kind == CurtainKind.Connect;
        BitmapImage? picture = Load(device ? view.Card?.ImagePath : view.Cover?.ImagePath);
        bool icon = !device && view.Cover?.Source == CurtainCoverSource.Icon;
        CoverIcon.Visibility = device && picture is null ? Visibility.Visible : Visibility.Collapsed;
        CoverIconPath.SetResourceReference(Path.DataProperty, IconKey(view.Card?.IconId));
        CoverPicture.Background = picture is not null && !icon ? new ImageBrush(picture) { Stretch = Stretch.UniformToFill } : null;
        CoverProgram.Source = icon ? picture : null;
        CoverInitials.Visibility = device || picture is not null ? Visibility.Collapsed : Visibility.Visible;
        CoverInitials.Text = CurtainCardStyle.Initials(view.Game);
        CoverTitle.Text = device ? view.Device : game;
        int color = device
            ? view.Card?.ColorId ?? ProfileCurtainSettings.DefaultColorId
            : CurtainCardStyle.ColorIndex(view.Game) + 1;
        Cover.SetResourceReference(Border.BackgroundProperty, "Brush.Card" + color.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>A copy of the cache, read whole so the file is not held; null draws the generated card.</summary>
    private static BitmapImage? Load(string? path)
    {
        if (path is null)
        {
            return null;
        }

        try
        {
            var picture = new BitmapImage();
            picture.BeginInit();
            picture.CacheOption = BitmapCacheOption.OnLoad;
            picture.UriSource = new Uri(path);
            picture.EndInit();
            picture.Freeze();
            return picture;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or FormatException or ArgumentException)
        {
            return null;
        }
    }

    private StackPanel Row(CurtainStepView step)
    {
        var slot = new Grid();
        slot.SetResourceReference(WidthProperty, "Size.Icon");
        slot.SetResourceReference(HeightProperty, "Size.Icon");

        if (step.State == CurtainStepState.Done)
        {
            var check = new Path { Stretch = Stretch.Uniform };
            check.SetResourceReference(Path.DataProperty, "Icon.Check");
            check.SetResourceReference(Shape.FillProperty, "Brush.Ok");
            check.SetResourceReference(WidthProperty, "Size.CurtainMark");
            check.SetResourceReference(HeightProperty, "Size.CurtainMark");
            slot.Children.Add(check);
        }
        else if (step.State == CurtainStepState.Running)
        {
            _spinner = new RotateTransform();
            var ring = new Ellipse { StrokeDashArray = [18, 6], RenderTransform = _spinner, RenderTransformOrigin = new System.Windows.Point(0.5, 0.5) };
            ring.SetResourceReference(Shape.StrokeProperty, "Brush.Accent");
            ring.SetResourceReference(Shape.StrokeThicknessProperty, "Line.Width");
            ring.SetResourceReference(WidthProperty, "Size.CurtainMark");
            ring.SetResourceReference(HeightProperty, "Size.CurtainMark");
            slot.Children.Add(ring);
        }

        var label = new TextBlock
        {
            Text = step.Argument is { } argument ? Format("Curtain.Step." + step.Text, argument) : Text("Curtain.Step." + step.Text),
            VerticalAlignment = VerticalAlignment.Center,
        };
        label.SetResourceReference(TextBlock.FontFamilyProperty, "Font.Text");
        label.SetResourceReference(TextBlock.FontSizeProperty, "FontSize.Subtitle");
        label.SetResourceReference(MarginProperty, "Space.Left.3");
        label.SetResourceReference(
            TextBlock.ForegroundProperty,
            step.State switch { CurtainStepState.Running => "Brush.Text", CurtainStepState.Done => "Brush.TextDim", _ => "Brush.TextMute" });

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.SetResourceReference(MarginProperty, "Space.Bottom.3");
        row.Children.Add(slot);
        row.Children.Add(label);
        return row;
    }

    /// <summary>The moving bar and the spinner run only while the curtain is up, and not with "reduce animations" on.</summary>
    private void Animate(bool on)
    {
        bool run = on && SystemParameters.ClientAreaAnimation;
        double width = (double)FindResource("Size.CurtainSegment");
        SegmentMove.BeginAnimation(TranslateTransform.XProperty, run ? Loop(-1.1 * width, 3 * width, _segmentLoop) : null);
        _spinner?.BeginAnimation(RotateTransform.AngleProperty, run ? Loop(0, 360, _spinLoop) : null);
    }

    private DoubleAnimation Loop(double from, double to, TimeSpan time)
    {
        var animation = new DoubleAnimation(from, to, time) { RepeatBehavior = RepeatBehavior.Forever };
        Timeline.SetDesiredFrameRate(animation, _frameRate);
        return animation;
    }

    private void FadeTo(double target, Action? done, bool atOnce = false)
    {
        var time = SystemParameters.ClientAreaAnimation && !atOnce ? (Duration)FindResource("Motion.Screen") : new Duration(TimeSpan.Zero);
        var animation = new DoubleAnimation(target, time);
        Timeline.SetDesiredFrameRate(animation, _frameRate);
        if (done is not null)
        {
            animation.Completed += (_, _) => done();
        }

        BeginAnimation(_fadeProperty, animation);
    }

    private void ApplyFade(double value)
    {
        if (_handle != 0)
        {
            ClickThroughWindow.SetAlpha(_handle, (byte)Math.Round(Math.Clamp(value, 0, 1) * byte.MaxValue));
        }
    }

    /// <summary>Covers the primary screen and scales the 1080p design to its height.</summary>
    private void Fit()
    {
        double width = SystemParameters.PrimaryScreenWidth;
        double height = SystemParameters.PrimaryScreenHeight;
        Left = 0;
        Top = 0;
        Width = width;
        Height = height;
        ScaleTo(height);
    }

    /// <summary>Scales the design to a screen <paramref name="height"/> high.</summary>
    internal void ScaleTo(double height)
    {
        double scale = height / DesignHeight;
        Root.LayoutTransform = new ScaleTransform(scale, scale);
    }

    private nint WndProc(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == WmStyleChanging)
        {
            handled = ClickThroughWindow.KeepLayered(wParam, lParam);
        }
        else if (message == WmDisplayChange && _open)
        {
            // The profile changes the resolution under the curtain: cover the new size.
            Dispatcher.BeginInvoke(Fit);
        }

        return 0;
    }

    private string Text(string key) => TryFindResource(key) as string ?? key;

    private string Format(string key, string value) => string.Format(CultureInfo.CurrentCulture, Text(key), value);
}

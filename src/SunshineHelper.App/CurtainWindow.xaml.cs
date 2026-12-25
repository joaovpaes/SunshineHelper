using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Launcher;
using SunshineHelper.Domain.Session;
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
    private bool _endsSession;
    private int _frameRate = 60;

    public CurtainWindow() => InitializeComponent();

    private bool _preview;

    /// <summary>"See the curtain" from the profile editor (E18t-2b): the window takes the focus, says how to close it and
    /// closes on a click, on Esc or when the focus leaves. Set before the window has a handle.</summary>
    internal bool IsPreview
    {
        get => _preview;
        init
        {
            _preview = value;
            if (!value)
            {
                return;
            }

            ShowActivated = true;
            Focusable = true;
            CloseHint.Visibility = Visibility.Visible;
            MouseUp += (_, _) => Dismiss();
            Deactivated += (_, _) => Dismiss();
            KeyDown += (_, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    Dismiss();
                }
            };
        }
    }

    /// <summary>Creates the window's handle with its styles, without showing it.</summary>
    internal nint PrepareHandle()
    {
        if (_handle != 0)
        {
            return _handle;
        }

        nint handle = new WindowInteropHelper(this).EnsureHandle();
        HwndSource.FromHwnd(handle)?.AddHook(WndProc);
        if (IsPreview)
        {
            ClickThroughWindow.ApplyFadeOnly(handle);
        }
        else
        {
            ClickThroughWindow.Apply(handle);
        }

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
        CatchMouse(_endsSession);
        Fit();

        // Fluid on fast screens: the animations follow the screen's refresh rate, and only while the curtain is up.
        _frameRate = Math.Max(60, WindowsScreenResolutions.RefreshRate());
        Show();
        if (IsPreview)
        {
            Activate();
        }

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
        CatchMouse(false);
        FadeTo(0, () =>
        {
            if (!_open)
            {
                Animate(false);
                if (IsPreview)
                {
                    Close();
                }
                else
                {
                    Hide();
                }
            }
        });
    }

    /// <summary>Back above a window that came over it: Steam's notices also stay on top (D-CORTINA-SAIDA-AVISO-STEAM).</summary>
    internal void Raise()
    {
        if (_open)
        {
            ClickThroughWindow.Raise(_handle);
        }
    }

    /// <summary>Windows' pointers come back when the session is undone, ~1 s before the device stops showing the screen
    /// (D-CORTINA-SAIDA-MOUSE): over a window that takes the mouse, the pointer is the window's own, and it has none.</summary>
    private void CatchMouse(bool on)
    {
        if (!IsPreview)
        {
            Cursor = on ? System.Windows.Input.Cursors.None : null;
            ClickThroughWindow.CatchMouse(_handle, on);
        }
    }

    /// <summary>Draws <paramref name="view"/>.</summary>
    internal void Render(CurtainView view)
    {
        _endsSession = CurtainRule.EndsSession(view.Kind);
        if (_open)
        {
            CatchMouse(_endsSession);
        }

        string game = view.Game ?? Text("Curtain.Game.Unknown");
        BrandText.Text = Format("Curtain.Brand", view.Device);

        (string eyebrow, string heading, string lead) = view.Kind switch
        {
            CurtainKind.Connect => (Format("Curtain.Connect.Eyebrow", view.Device), Format("Curtain.Connect.Title", view.Device), Format("Curtain.Connect.Lead", view.Profile ?? string.Empty)),
            CurtainKind.Launch => (view.Source ?? "Playnite", Format("Curtain.Launch.Title", game), Text("Curtain.Launch.Lead")),
            CurtainKind.Close or CurtainKind.GameEnded => (game, Format("Curtain.Close.Title", game), Text("Curtain.Close.Lead")),
            CurtainKind.EndSession or CurtainKind.PlayniteLeft => (Format("Curtain.Connect.Eyebrow", view.Device), Text("Curtain.EndSession.Title"), Text("Curtain.Launch.Lead")),
            _ => ("Playnite", Text("Curtain.Back.Title"), Text("Curtain.Launch.Lead")),
        };
        Eyebrow.Text = eyebrow.ToUpper(CultureInfo.CurrentUICulture);
        Heading.Text = heading;
        Lead.Text = lead;

        RenderCover(view, game);
        RenderAttention(view, game);

        _spinner = null;
        Steps.Children.Clear();
        foreach (CurtainStepView step in view.Steps)
        {
            Steps.Children.Add(Row(step.Text == CurtainStepText.ClosingLeftover ? step with { Argument = Holder(view.HeldBy) } : step));
        }

        if (_open)
        {
            Animate(true);
        }
    }

    /// <summary>The bar at the bottom: the question about the game that does not leave, about what keeps the stream open or about a store,
    /// or only the way out (CE2, CE3).</summary>
    private void RenderAttention(CurtainView view, string game)
    {
        Attention.Visibility = view.AboutGame is not null || view.Attention is not null || view.Exit is not null ? Visibility.Visible : Visibility.Collapsed;
        string? exit = view.Exit is { } way ? Text("Curtain.Exit." + way) : null;
        if (view.AboutGame is { } about)
        {
            string text = "Curtain." + about;
            string title = Format(text + ".Title", about == GameQuestion.HoldsStream ? Holder(view.HeldBy) : game);

            // "o jogo" starts the sentence when nobody knows the name; a name stays as it is written.
            Ask(
                view.Game is null ? char.ToUpper(title[0], CultureInfo.CurrentCulture) + title[1..] : title,
                Text(text + ".Lead"),
                a: Text("Curtain.Question.End"),
                b: Text(text + ".Leave"));
        }
        else if (view.Attention is { } launcher)
        {
            string name = Text("Curtain.Launcher." + launcher);
            string lead = Text(
                view.Kind != CurtainKind.Launch ? "Curtain.Attention.Lead"
                : LauncherCatalog.Of(launcher).WaitsForPlay ? "Curtain.Attention.Lead.Play"
                : "Curtain.Attention.Lead.Launch");
            Ask(
                Format("Curtain.Attention.Title", name),
                exit is null ? lead : lead + " " + Text("Curtain.Exit.Lead"),
                a: Format("Curtain.Attention.Show", name),
                b: exit ?? Text("Curtain.Attention.Wait"));
        }
        else if (exit is not null && CurtainRule.EndsSession(view.Kind))
        {
            string lead = view.HeldBy is null ? Text("Curtain.NotOver.Lead") : Format("Curtain.NotOver.Lead.Held", Holder(view.HeldBy));
            Ask(Text("Curtain.NotOver.Title"), lead, a: null, b: exit);
        }
        else if (exit is not null)
        {
            Ask(Text("Curtain.Exit.Title"), Text("Curtain.Exit.Lead"), a: null, b: exit);
        }
    }

    /// <summary>What keeps the stream open, as the person reads it: "Battle.net", or "editor and 2 more".</summary>
    private string Holder(LiveHolder? holder)
    {
        string name = holder?.Store is { } store ? Text("Curtain.Launcher." + store) : holder?.Name ?? string.Empty;
        return holder is { Others: > 0 and int others } ? string.Format(CultureInfo.CurrentCulture, Text("Curtain.Holder.Several"), name, others) : name;
    }

    /// <param name="title">May begin with an article ("a Steam"), so it gets a capital.</param>
    /// <param name="lead">What the person needs to know to choose.</param>
    /// <param name="a">What A does; null when only B does something.</param>
    /// <param name="b">What B does.</param>
    private void Ask(string title, string lead, string? a, string b)
    {
        AttentionTitle.Text = string.Concat(title[..1].ToUpper(CultureInfo.CurrentUICulture), title.AsSpan(1));
        AttentionLead.Text = lead;
        ShowKey.Visibility = ShowText.Visibility = a is null ? Visibility.Collapsed : Visibility.Visible;
        ShowText.Text = a;
        WaitText.Text = b;
        ControllerGlyphs.Show(ShowKey, [GamepadButtons.A], _ => Text("Button.A"), compact: true);
        ControllerGlyphs.Show(WaitKey, [GamepadButtons.B], _ => Text("Button.B"), compact: true);
    }

    /// <summary>The device's card when connecting and when ending the session (the profile's icon over its colour, or its picture). For a game: Playnite's cover, or the
    /// program's icon or the initials over a colour of the name.</summary>
    private void RenderCover(CurtainView view, string game)
    {
        if (view.Kind == CurtainKind.Connect || CurtainRule.EndsSession(view.Kind))
        {
            Card.ShowDevice(
                view.Card?.IconId ?? ProfileCurtainSettings.DefaultIconId,
                view.Card?.ColorId ?? ProfileCurtainSettings.DefaultColorId,
                view.Card?.ImagePath,
                view.Device);
            return;
        }

        Card.ShowGame(
            view.Cover?.ImagePath,
            view.Cover?.Source == CurtainCoverSource.Icon,
            CurtainCardStyle.Initials(view.Game),
            CurtainCardStyle.ColorIndex(view.Game) + 1,
            game);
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
            // The profile changes the resolution under the curtain: cover the new size. The crash guard hears of an error.
            _ = Dispatcher.BeginInvoke(Fit);
        }

        return 0;
    }

    private string Text(string key) => TryFindResource(key) as string ?? key;

    private string Format(string key, string value) => string.Format(CultureInfo.CurrentCulture, Text(key), value);
}

using System.Globalization;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Infrastructure.Display;
using SunshineHelper.Infrastructure.Overlay;
using Brush = System.Windows.Media.Brush;

namespace SunshineHelper.App;

/// <summary>
/// The overlay window (docs/adr/0015-overlay-pelo-controle.md, E19a): a panel on the left of the main
/// screen in the style of the Xbox Guide, always on top, over a dimmed screen. It has no buttons of its
/// own: the controller moves through it (see <see cref="OverlaySession"/>), so it never needs the focus
/// to work. Everything is drawn from an <see cref="OverlayModel"/> on each change, with Sunrise DS keys only.
/// This file is the window itself: how it covers the game, comes in and leaves. What it draws is in the parts beside it
/// (<c>Panel</c>, <c>Parts</c>, <c>Confirm</c> and one for each tab).
/// </summary>
public partial class OverlayWindow : Window, IOverlaySurface
{
    private const double BaseHeight = 1080;
    private const double PanelWidthShare = 0.4;
    private const double ScrimOpacity = 0.55;

    private bool _leaving;
    private readonly Brush _surface;
    private readonly Brush _raised;
    private readonly Brush _line;
    private readonly Brush _text;
    private readonly Brush _dim;
    private readonly Brush _info;
    private readonly Brush _accent;
    private readonly Brush _ok;
    private readonly Brush _warn;
    private readonly Brush _danger;
    private readonly Brush _ground;

    /// <summary>The name shown for a program in the questions (the game's name in Playnite when
    /// the extension tells it, else the process name).</summary>
    internal Func<string?, string> DisplayName { get; set; } = name => name ?? string.Empty;

    public OverlayWindow()
    {
        InitializeComponent();

        // Always dark: this window carries its own copy of the dark colors, over whatever theme the app has.
        const string Theme = "Dark";
        Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/SunshineHelper;component/Themes/Colors.{Theme}.xaml"),
        });
        _surface = Br("Brush.Surface");
        _raised = Br("Brush.SurfaceRaised");
        _line = Br("Brush.Line");
        _text = Br("Brush.Text");
        _dim = Br("Brush.TextDim");
        _info = Br("Brush.Info");
        _accent = Br("Brush.AccentText");
        _ok = Br("Brush.Ok");
        _warn = Br("Brush.Warn");
        _danger = Br("Brush.Danger");
        _ground = Br("Brush.Bg");

        FontFamily = (System.Windows.Media.FontFamily)FindResource("Font.Text");
        Scrim.Background = Br("Brush.Bg");
        Scrim.Opacity = ScrimOpacity;
        PanelBorder.Background = Br("Brush.SurfaceOverlay");
        PanelBorder.BorderBrush = _line;
        PanelBorder.BorderThickness = (Thickness)FindResource("Line.Right");
        FooterHost.Background = Br("Brush.Surface");
        FooterHost.BorderBrush = _line;
        FooterHost.BorderThickness = (Thickness)FindResource("Line.Top");
        ConfirmLayer.Background = Br("Brush.SurfaceOverlay");

        FitToScreen();
    }

    /// <summary>Windows mixes the window with the game, instead of WPF copying every frame back from the graphics card
    /// (D-OVERLAY-PAUSA-QUADROS). Set before the window has a handle.</summary>
    internal bool BlendedByWindows
    {
        get => _blended && !Covers;
        init
        {
            _blended = value;
            AllowsTransparency = !value && !Covers;
        }
    }

    private bool _blended;

    /// <summary>PV2 (D-OVERLAY-PAUSA-QUADROS): the picture of the frozen game, shown under the
    /// veil in an opaque window, so with FreeSync the screen no longer follows the stopped game. Same look; it takes
    /// precedence over <see cref="BlendedByWindows"/>. Set before the window has a handle.</summary>
    internal System.Windows.Media.ImageSource? GamePicture
    {
        get => Picture.Source;
        init
        {
            Picture.Source = value;
            if (value is not null)
            {
                AllowsTransparency = false;
                Background = _ground;
            }
        }
    }

    /// <summary>True when the window shows the picture of the game instead of the game itself.</summary>
    internal bool Covers => Picture.Source is not null;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        if (BlendedByWindows && HwndSource.FromHwnd(new WindowInteropHelper(this).Handle) is { CompositionTarget: { } target } source)
        {
            target.BackgroundColor = System.Windows.Media.Colors.Transparent;
            if (!GlassWindow.Apply(source.Handle))
            {
                CadenceLog?.Invoke("Windows refused to mix the overlay with the game: the background is black");
            }
        }
    }

    /// <summary>Takes the whole main screen, in device-independent units.</summary>
    private void FitToScreen()
    {
        Left = 0;
        Top = 0;
        Width = SystemParameters.PrimaryScreenWidth;
        Height = SystemParameters.PrimaryScreenHeight;

        // Designed for a 1080p-high screen; a smaller or bigger screen scales it.
        double scale = Math.Clamp(Height / BaseHeight, 0.6, 2.5);
        PanelBorder.Width = Math.Min(Width, Width * PanelWidthShare);
        var transform = new System.Windows.Media.ScaleTransform(scale, scale);
        PanelHost.LayoutTransform = transform;
        FooterHost.LayoutTransform = transform;
        ConfirmLayer.LayoutTransform = transform;
    }

    /// <summary>The window's handle, to give it the focus. Created on first use.</summary>
    internal nint Handle => new WindowInteropHelper(this).EnsureHandle();

    nint IOverlaySurface.Handle => Handle;

    void IOverlaySurface.Open(bool takeFocus) => Open(takeFocus);

    void IOverlaySurface.Render(OverlayModel model, OverlayView view) => Render(model, view);

    void IOverlaySurface.Close() => Dismiss();

    /// <summary>A frozen game stays at the old size after the resolution changes: the window takes the
    /// new screen and the scrim stops letting through (D-OVERLAY-RESOLUCAO-CONGELADO). With the picture of the game the
    /// window is already opaque, so the veil stays as it is (FL2): the picture fills the new screen as far as its own
    /// proportions go, not cut (it would look like a zoom) nor stretched.</summary>
    bool IOverlaySurface.CoverBehind()
    {
        FitToScreen();
        if (Covers)
        {
            Picture.Stretch = System.Windows.Media.Stretch.Uniform;
            return true;
        }

        Scrim.Opacity = 1;
        return false;
    }

    /// <summary>PV2: the window opened unseen before the game froze takes the picture now. Only a window mixed by
    /// Windows can: one mixed by WPF stays see-through for good once it has a handle. The glass goes away, so Windows
    /// sees an opaque window over the game, as with <see cref="GamePicture"/>.</summary>
    bool IOverlaySurface.CoverWith(ScreenPicture picture)
    {
        if (AllowsTransparency || picture.Image is not System.Windows.Media.ImageSource image)
        {
            return false;
        }

        Picture.Source = image;
        Background = _ground;
        if (HwndSource.FromHwnd(new WindowInteropHelper(this).Handle) is { } source && !GlassWindow.Remove(source.Handle))
        {
            CadenceLog?.Invoke("Windows refused to stop mixing the overlay with the game: the picture shows, the game stays behind it");
        }

        return true;
    }

    /// <summary>Told the frame count of each slide (D-OVERLAY-FLUIDEZ-60FPS); null measures nothing.</summary>
    internal Action<string>? CadenceLog { get; set; }

    /// <summary>False when Windows is set to reduce animations.</summary>
    internal bool Animates { get; set; } = SystemParameters.ClientAreaAnimation;

    /// <summary>Shows the window. With <paramref name="takeFocus"/> false it opens without being
    /// activated, so the game keeps the focus.</summary>
    internal void Open(bool takeFocus)
    {
        ShowActivated = takeFocus;
        var slide = MoveAway();
        Show();
        SlideIn(slide);
    }

    /// <summary>Set between opening unseen and coming in (<see cref="IOverlaySurface.Reveal"/>).</summary>
    private bool _hidden;

    private System.Windows.Media.TranslateTransform? _waiting;

    void IOverlaySurface.OpenHidden()
    {
        // Seen by Windows (the administrator task looks for a visible topmost window), not by the person.
        _hidden = true;
        ShowActivated = false;
        Root.Opacity = 0;
        _waiting = MoveAway();
        Show();
    }

    void IOverlaySurface.Reveal()
    {
        if (!_hidden)
        {
            return;
        }

        _hidden = false;
        Root.Opacity = 1;
        SlideIn(_waiting);
    }

    void IOverlaySurface.OpenOffScreen()
    {
        // The panel stays in its place and opaque: what is not drawn would still be paid for by the first opening.
        _hidden = true;
        ShowActivated = false;
        Left = SystemParameters.VirtualScreenLeft - (2 * Width);
        Show();
    }

    private System.Windows.Media.TranslateTransform? MoveAway()
    {
        // The panel leaves the screen before Show, which draws a first frame at once: set after it, the
        // overlay showed whole for an instant and only then slid in.
        if (!Animates)
        {
            return null;
        }

        var slide = new System.Windows.Media.TranslateTransform(-PanelBorder.Width, 0);
        PanelBorder.RenderTransform = slide;
        return slide;
    }

    /// <summary>The way in (Motion.Overlay); nothing to do when Windows is set to reduce animations.</summary>
    private void SlideIn(System.Windows.Media.TranslateTransform? slide) =>
        slide?.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, Motion(slide.X, 0, "slide in"));

    /// <summary>
    /// The way out: the panel slides back to the left while the window fades, then it closes. It does not
    /// wait: the session gives the focus back to the game meanwhile. With reduced animations, or when the
    /// window is not on screen, it closes at once.
    /// </summary>
    internal void Dismiss()
    {
        if (_leaving)
        {
            return;
        }

        if (!Animates || !IsVisible || _hidden)
        {
            Close();
            return;
        }

        _leaving = true;
        IsHitTestVisible = false;
        if (PanelBorder.RenderTransform is not System.Windows.Media.TranslateTransform slide)
        {
            slide = new System.Windows.Media.TranslateTransform();
            PanelBorder.RenderTransform = slide;
        }

        var fade = Motion(1, 0);
        fade.Completed += (_, _) => Close();
        slide.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, Motion(slide.X, -PanelBorder.Width, "slide out"));
        Root.BeginAnimation(OpacityProperty, fade);
    }

    /// <summary>A move of the panel: Motion.Overlay and Motion.Curve, at the refresh rate of the screen.</summary>
    private DoubleAnimationUsingKeyFrames Motion(double from, double to, string? measure = null)
    {
        var animation = new DoubleAnimationUsingKeyFrames
        {
            KeyFrames =
            {
                new SplineDoubleKeyFrame(from, KeyTime.FromPercent(0)),
                new SplineDoubleKeyFrame(to, KeyTime.FromPercent(1), (KeySpline)FindResource("Motion.Curve")),
            },
            Duration = (Duration)FindResource("Motion.Overlay"),
        };
        int asked = Math.Max(60, WindowsScreenResolutions.RefreshRate());
        Timeline.SetDesiredFrameRate(animation, asked);
        if (measure is not null)
        {
            Measure(animation, measure, asked);
        }

        return animation;
    }

    /// <summary>Counts the frames WPF draws while <paramref name="animation"/> runs and tells the log
    /// (D-OVERLAY-FLUIDEZ-60FPS). Listening costs only for the length of the slide.</summary>
    private void Measure(Timeline animation, string what, int asked)
    {
        if (CadenceLog is not { } log)
        {
            return;
        }

        var cadence = new FrameCadence();
        // D-OVERLAY-PAUSA-QUADROS: frames come on this thread, so work right after the slide was asked delays the first one.
        long slideAsked = System.Diagnostics.Stopwatch.GetTimestamp();
        int firstFrameMs = -1;
        void OnRendering(object? sender, EventArgs e)
        {
            if (e is System.Windows.Media.RenderingEventArgs rendering)
            {
                if (firstFrameMs < 0)
                {
                    firstFrameMs = (int)System.Diagnostics.Stopwatch.GetElapsedTime(slideAsked).TotalMilliseconds;
                }

                cadence.Tick(rendering.RenderingTime);
            }
        }

        System.Windows.Media.CompositionTarget.Rendering += OnRendering;
        animation.Completed += (_, _) =>
        {
            System.Windows.Media.CompositionTarget.Rendering -= OnRendering;
            log(cadence.Describe(what, asked)
                + string.Create(CultureInfo.InvariantCulture, $"; first frame {firstFrameMs} ms after asked")
                + (Covers ? "; over the picture of the game" : BlendedByWindows ? "; mixed by Windows" : "; mixed by WPF"));
        };
    }
}

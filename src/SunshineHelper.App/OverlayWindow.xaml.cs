using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using SunshineHelper.Application.Controller;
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
/// </summary>
public partial class OverlayWindow : Window, IOverlaySurface
{
    private const double BaseHeight = 1080;
    private const double PanelWidthShare = 0.4;
    private const double ScrimOpacity = 0.55;

    /// <summary>Marks a row card the controller moves over (the tests find the rows by it).</summary>
    internal const string RowTag = "overlay-row";

    /// <summary>Marks what did not work at the start of the stream (the tests find it by it).</summary>
    internal const string StartNoteTag = "overlay-start-note";

    /// <summary>Resolution, HDR and FPS refused at once take 9 lines on a 16:10 screen.</summary>
    private const int StartNoteLines = 10;

    /// <summary>The text sizes of the overlay (TV scale of the design system).</summary>
    private enum FS
    {
        Body,
        Item,
        Title,
    }

    private bool _tabHintsOn;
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
    /// new screen and the scrim stops letting through (D-OVERLAY-RESOLUCAO-CONGELADO).</summary>
    void IOverlaySurface.CoverBehind()
    {
        FitToScreen();
        Scrim.Opacity = 1;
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

    /// <summary>Draws the screen on show and the question from the model.</summary>
    internal void Render(OverlayModel model, OverlayView view)
    {
        PanelHost.Children.Clear();
        FooterHost.Child = null;
        _tabHintsOn = !model.Confirming
            && !model.ConfirmingCloseGame
            && !model.ConfirmingEndSession
            && model.NewProfile is null
            && model.Windows?.Confirming is null
            && model.Adjust?.SavePlan is null
            && !(model.Screen == OverlayScreen.Control && model.Control?.Recording is not null);
        PanelHost.Children.Add(BuildTabs(model));
        PanelHost.Children.Add(BuildStatus(view));

        switch (model.Screen)
        {
            case OverlayScreen.Profiles when model.Profiles is { } profiles:
                RenderProfiles(profiles, view);
                break;
            case OverlayScreen.Adjust when model.Adjust is { } adjust:
                RenderAdjust(adjust, model, view);
                break;
            case OverlayScreen.Shortcuts when model.Shortcuts is { } shortcuts:
                RenderShortcuts(shortcuts, view);
                break;
            case OverlayScreen.Windows when model.Windows is { } windows:
                RenderWindows(windows, view);
                break;
            case OverlayScreen.Control when model.Control is { } control:
                RenderControl(control, view);
                break;
            case OverlayScreen.Problem:
                RenderProblem(model, view);
                break;
            default:
                RenderHome(model, view);
                break;
        }

        RenderConfirm(model);
    }

    private void RenderHome(OverlayModel model, OverlayView view)
    {
        AddHeader(Text("Overlay.Title"), view);
        AddStartNote(view.StartNote);
        AddNowPlaying(view.NowPlaying);

        foreach (var item in OverlayModel.ItemsOf(model.Screen).Where(model.IsVisible))
        {
            PanelHost.Children.Add(BuildRow(item, model, view));
        }

        AddNote(view);
        SetFooter(BuildFooter(model, view));
    }

    /// <summary>The Problem tab: restore the PC, make the diagnostic package and keep the evidence of a problem.</summary>
    private void RenderProblem(OverlayModel model, OverlayView view)
    {
        AddHeader(Text("Overlay.Problem.Title"), view);

        foreach (var item in OverlayModel.ItemsOf(OverlayScreen.Problem).Where(model.IsVisible))
        {
            PanelHost.Children.Add(BuildRow(item, model, view));
        }

        AddNote(view);
        SetFooter(BuildFooter(model, view));
    }

    /// <summary>The chips under the title of every tab: what the overlay did to the PC.</summary>
    private void AddChips(OverlayView view)
    {
        if (!view.GameFrozen && !view.PlayniteMuted)
        {
            return;
        }

        var chips = new WrapPanel { Margin = Mar(24, 0, 24, 16) };
        if (view.GameFrozen)
        {
            chips.Children.Add(Chip("Icon.Snowflake", Text("Overlay.Chip.GameFrozen"), _info));
        }

        if (view.PlayniteMuted)
        {
            chips.Children.Add(Chip("Icon.SpeakerMute", Text("Overlay.Chip.PlayniteMuted"), _dim));
        }

        PanelHost.Children.Add(chips);
    }

    private Border Chip(string icon, string text, Brush color)
    {
        var row = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
        var glyph = Glyph(icon, color, "Size.NavIcon");
        glyph.Margin = Mar(0, 0, 8, 0);
        row.Children.Add(glyph);
        row.Children.Add(Center(Block(text, FS.Body, color, bold: true)));

        return new Border
        {
            Margin = Mar(0, 0, 8, 0),
            Padding = (Thickness)FindResource("Pad.Chip"),
            CornerRadius = Rad("Radius.Small"),
            Background = TintOf(color),
            Child = row,
        };
    }

    private void RenderProfiles(ProfilesModel profiles, OverlayView view)
    {
        AddHeader(Text("Overlay.Profiles.Title"), view);

        var entries = profiles.Entries;
        if (entries.Count == 0 && profiles.NewProfileDevice is null)
        {
            PanelHost.Children.Add(BuildNote(Text("Overlay.Profiles.None"), OverlayNoteKind.Info));
        }

        for (int i = 0; i < entries.Count; i++)
        {
            PanelHost.Children.Add(BuildProfileRow(entries[i], i == profiles.SelectedIndex));
        }

        if (profiles.NewProfileDevice is { } device)
        {
            PanelHost.Children.Add(BuildNewProfileRow(device, profiles.IsCreateSelected));
        }

        AddNote(view);

        var hints = Hints();
        if (!view.Busy)
        {
            if (profiles.IsCreateSelected)
            {
                hints.Children.Add(Hint("A", _ok, Text("Overlay.Hint.CreateProfile")));
            }
            else if (entries.Count > 0)
            {
                hints.Children.Add(Hint("A", _ok, Text("Overlay.Hint.Apply")));
            }

            hints.Children.Add(Hint("B", _danger, Text("Overlay.Hint.Back")));
        }

        SetFooter(hints);
    }

    private void RenderShortcuts(ShortcutsModel shortcuts, OverlayView view)
    {
        AddHeader(Text("Overlay.Shortcuts.Title"), view);

        if (shortcuts.Shortcuts.Count == 0)
        {
            PanelHost.Children.Add(BuildNote(Text("Overlay.Shortcuts.None"), OverlayNoteKind.Info));
        }

        for (int i = 0; i < shortcuts.Shortcuts.Count; i++)
        {
            PanelHost.Children.Add(BuildShortcutRow(shortcuts.Shortcuts[i], i == shortcuts.SelectedIndex));
        }

        AddNote(view);

        var hints = Hints();
        if (shortcuts.Shortcuts.Count > 0)
        {
            hints.Children.Add(Hint("A", _ok, Text("Overlay.Hint.Send")));
        }

        hints.Children.Add(Hint("B", _danger, Text("Overlay.Hint.Back")));
        SetFooter(hints);
    }

    /// <summary>A row of the Resources part (I41b): the name, and how it is now on the right, where the value of a
    /// Screen row goes; greyed out while nothing would undo the change.</summary>
    private void AddFeatureRow(AdjustModel adjust, AdjustField field, string labelKey, string stateKey, bool lit, string icon)
    {
        bool available = adjust.IsAvailable(field);
        var badge = Badge(Text(stateKey), lit && available ? _ok : _dim, new Thickness(0));
        badge.VerticalAlignment = System.Windows.VerticalAlignment.Center;

        var content = new DockPanel();
        DockPanel.SetDock(badge, Dock.Right);
        content.Children.Add(badge);
        content.Children.Add(Block(Text(labelKey), FS.Item, _text));

        PanelHost.Children.Add(RowCard(content, adjust.Selected == field, available, icon));
    }

    /// <summary>The name of a part of the "Settings and features" tab, above its rows.</summary>
    private void AddPartTitle(string key) =>
        PanelHost.Children.Add(Block(Text(key), FS.Body, _dim, bold: true, margin: Mar(24, 8, 24, 8)));

    private Border BuildShortcutRow(Domain.Settings.KeyShortcut shortcut, bool selected)
    {
        var keys = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = System.Windows.VerticalAlignment.Center };
        foreach (string key in shortcut.Keys)
        {
            var label = Center(Block(key, FS.Body, _text, bold: true));
            label.FontFamily = (System.Windows.Media.FontFamily)FindResource("Font.Mono");
            keys.Children.Add(new Border { Style = (Style)FindResource("Keycap"), Child = label });
        }

        var content = new DockPanel();
        DockPanel.SetDock(keys, Dock.Right);
        content.Children.Add(keys);
        content.Children.Add(Block(ShortcutNames.Of(shortcut, Text), FS.Item, _text));

        return RowCard(content, selected, available: true, "Icon.Keyboard");
    }

    private void RenderAdjust(AdjustModel adjust, OverlayModel model, OverlayView view)
    {
        AddHeader(Text("Overlay.Adjust.Title"), view);

        bool hasFeatures = adjust.Has(AdjustField.RtssOsd) || adjust.Has(AdjustField.Mouse);
        if (hasFeatures)
        {
            AddPartTitle("Overlay.Adjust.Screen");
        }

        AddAdjustRow(adjust, AdjustField.Resolution, "Overlay.Adjust.Resolution", ResolutionText(adjust.PendingResolution));
        AddAdjustRow(adjust, AdjustField.Hdr, "Overlay.Adjust.Hdr", HdrText(adjust.PendingHdr));
        AddAdjustRow(adjust, AdjustField.FpsLimit, "Overlay.Adjust.Fps", FpsText(adjust.PendingFpsLimit));

        if (hasFeatures)
        {
            AddPartTitle("Overlay.Adjust.Features");
        }

        if (adjust.Has(AdjustField.RtssOsd))
        {
            bool? osd = model.RtssOsd;
            string state = !adjust.IsAvailable(AdjustField.RtssOsd) || osd is null ? "Overlay.RtssOsd.Closed" : osd.Value ? "Overlay.RtssOsd.On" : "Overlay.RtssOsd.Off";
            AddFeatureRow(adjust, AdjustField.RtssOsd, "Overlay.Item.RtssOsd", state, osd == true, "Icon.Gauge");
        }

        if (adjust.Has(AdjustField.Mouse))
        {
            bool? hidden = model.CursorHidden;
            string state = !adjust.IsAvailable(AdjustField.Mouse) || hidden is null ? "Overlay.Mouse.Unavailable" : hidden.Value ? "Overlay.Mouse.HiddenState" : "Overlay.Mouse.ShownState";
            AddFeatureRow(adjust, AdjustField.Mouse, "Overlay.Item.Mouse", state, hidden == true, "Icon.Cursor");
        }

        AddNote(view);

        var hints = Hints();
        if (!view.Busy && AdjustModel.IsFeature(adjust.Selected))
        {
            string action = adjust.Selected == AdjustField.Mouse
                ? (model.CursorHidden == true ? "Overlay.Hint.Show" : "Overlay.Hint.Hide")
                : (model.RtssOsd == true ? "Overlay.Hint.TurnOff" : "Overlay.Hint.TurnOn");
            hints.Children.Add(Hint("A", _ok, Text(action)));
            hints.Children.Add(Hint("B", _danger, Text("Overlay.Hint.Back")));
        }
        else if (!view.Busy)
        {
            hints.Children.Add(Hint("✚", _dim, Text("Overlay.Hint.Change")));
            if (adjust.HasPending)
            {
                hints.Children.Add(Hint("A", _ok, Text("Overlay.Hint.Apply")));
            }

            hints.Children.Add(Hint("Y", _warn, Text("Overlay.Hint.BackToProfile")));

            // X is dimmed while it cannot work; pressing it says why.
            var save = Hint("X", _info, Text(adjust.CreatesProfile ? "Overlay.Hint.CreateProfile" : "Overlay.Hint.SaveProfile"));
            if (adjust.SaveBlock != AdjustSaveBlock.None)
            {
                save.Opacity = 0.35;
            }

            hints.Children.Add(save);
            hints.Children.Add(Hint("B", _danger, Text("Overlay.Hint.Back")));
        }

        SetFooter(hints);
    }

    private void AddAdjustRow(AdjustModel adjust, AdjustField field, string labelKey, string valueText)
    {
        bool selected = adjust.Selected == field;
        bool pending = adjust.IsPending(field);

        var label = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = System.Windows.VerticalAlignment.Center };
        label.Children.Add(Block(Text(labelKey), FS.Item, _text));
        if (pending)
        {
            label.Children.Add(Badge(Text("Overlay.Adjust.Pending"), _warn, Mar(12, 0, 0, 0)));
        }

        var value = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = System.Windows.VerticalAlignment.Center };
        value.Children.Add(Arrow("‹", adjust.CanStep(field, -1)));
        var valueBlock = Block(valueText, FS.Item, pending ? _warn : _text, bold: true, margin: Mar(10, 0, 10, 0));
        valueBlock.SetResourceReference(MinWidthProperty, "Size.FieldValue");
        valueBlock.TextAlignment = TextAlignment.Center;
        valueBlock.VerticalAlignment = System.Windows.VerticalAlignment.Center;
        value.Children.Add(valueBlock);
        value.Children.Add(Arrow("›", adjust.CanStep(field, 1)));

        var content = new DockPanel();
        DockPanel.SetDock(value, Dock.Right);
        content.Children.Add(value);
        content.Children.Add(label);

        PanelHost.Children.Add(RowCard(content, selected, available: true, field switch
        {
            AdjustField.Resolution => "Icon.Monitor",
            AdjustField.Hdr => "Icon.HalfCircle",
            _ => "Icon.Gauge",
        }));
    }

    private Border BuildProfileRow(ProfileEntry entry, bool selected)
    {
        var texts = new StackPanel();
        texts.Children.Add(Block(entry.Profile.Name, FS.Item, _text));
        texts.Children.Add(Block(entry.IsActive ? Text("Overlay.Profiles.InUse") : Summary(entry.Profile), FS.Body, _dim));

        var tags = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = System.Windows.VerticalAlignment.Center };
        if (entry.IsActive)
        {
            tags.Children.Add(Badge(Text("Overlay.Profiles.Active"), _ok, Mar(8, 0, 0, 0)));
        }

        if (entry.IsForThisDevice)
        {
            tags.Children.Add(Badge(Text("Overlay.Profiles.ForDevice"), _accent, Mar(8, 0, 0, 0)));
        }

        var content = new DockPanel();
        DockPanel.SetDock(tags, Dock.Right);
        content.Children.Add(tags);
        content.Children.Add(texts);

        return RowCard(content, selected, available: true, "Icon.Devices");
    }

    /// <summary>The values a profile asks for, in one line.</summary>
    private string Summary(Domain.Settings.ClientProfile profile)
    {
        var display = profile.Display;

        string resolution = display.Resolution.Mode switch
        {
            Domain.Settings.ProfileValueMode.Fixed when display.Resolution.FixedValue is { } fixedValue => ResolutionText(fixedValue),
            Domain.Settings.ProfileValueMode.FollowClient => Text("Overlay.Summary.Res.Follow"),
            _ => Text("Overlay.Summary.Res.Keep"),
        };

        string hdr = display.Hdr.Mode switch
        {
            Domain.Settings.ProfileValueMode.Fixed => Text(display.Hdr.FixedValue ? "Overlay.Summary.Hdr.On" : "Overlay.Summary.Hdr.Off"),
            Domain.Settings.ProfileValueMode.FollowClient => Text("Overlay.Summary.Hdr.Follow"),
            _ => Text("Overlay.Summary.Hdr.Keep"),
        };

        string fps = display.FpsLimit.Mode switch
        {
            Domain.Settings.ProfileValueMode.Fixed => Fill("Overlay.Summary.Fps.Fixed", display.FpsLimit.FixedValue.ToString(CultureInfo.InvariantCulture)),
            Domain.Settings.ProfileValueMode.FollowClient => Text("Overlay.Summary.Fps.Follow"),
            _ => Text("Overlay.Summary.Fps.Keep"),
        };

        return resolution + " · " + hdr + " · " + fps;
    }

    private string ResolutionText(Domain.Settings.Resolution? resolution) => resolution is null
        ? Text("Overlay.Adjust.Original")
        : string.Create(CultureInfo.InvariantCulture, $"{resolution.Width}×{resolution.Height}");

    private string HdrText(bool? hdr) => hdr switch
    {
        true => Text("Overlay.Adjust.On"),
        false => Text("Overlay.Adjust.Off"),
        _ => Text("Overlay.Adjust.Original"),
    };

    private string FpsText(int? limit) => limit switch
    {
        null => Text("Overlay.Adjust.Original"),
        0 => Text("Overlay.Adjust.NoLimit"),
        { } cap => Fill("Overlay.Adjust.FpsValue", cap.ToString(CultureInfo.InvariantCulture)),
    };

    /// <summary>A text with its <c>{0}</c> filled in.</summary>
    private string Fill(string key, string value) =>
        Text(key).Replace("{0}", value, StringComparison.Ordinal);

    private Border BuildStatus(OverlayView view)
    {
        var dot = new Border
        {
            Background = view.StatusIdle ? _dim : _ok,
            CornerRadius = Rad("Radius.Pill"),
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Margin = (Thickness)FindResource("Space.Chip"),
        };
        dot.SetResourceReference(WidthProperty, "Size.Dot");
        dot.SetResourceReference(HeightProperty, "Size.Dot");

        var row = new DockPanel();
        DockPanel.SetDock(dot, Dock.Left);
        row.Children.Add(dot);
        row.Children.Add(Block(view.StatusText, FS.Body, _dim));

        return new Border { Margin = Mar(24, 16, 24, 0), Child = row };
    }

    /// <summary>The tabs of the Guide, between the LB and RB caps; the one on show is lit, the ones that
    /// do not work now are dimmed.</summary>
    private Border BuildTabs(OverlayModel model)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.Children.Add(PadCap("LB", _dim, Mar(0, 0, 8, 0)));

        int column = 1;
        foreach (var screen in OverlayModel.Tabs)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            bool on = screen == model.Screen;

            var bar = new Border
            {
                Background = on ? Br("Brush.Accent") : null,
                VerticalAlignment = System.Windows.VerticalAlignment.Bottom,
                CornerRadius = Rad("Radius.XSmall"),
            };
            bar.SetResourceReference(HeightProperty, "Size.NavBar");

            var tab = new Grid { Background = on ? _raised : null, Opacity = model.IsAvailable(screen) ? 1 : 0.45 };
            tab.SetResourceReference(HeightProperty, "Size.Control");
            tab.Children.Add(Glyph(TabIcon(screen), on ? _text : _dim, "Size.NavIcon"));
            tab.Children.Add(bar);
            Grid.SetColumn(tab, column++);
            grid.Children.Add(tab);
        }

        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var right = PadCap("RB", _dim, Mar(8, 0, 0, 0));
        Grid.SetColumn(right, column);
        grid.Children.Add(right);

        return new Border { Margin = Mar(24, 24, 24, 0), Child = grid };
    }

    private static string TabIcon(OverlayScreen screen) => screen switch
    {
        OverlayScreen.Profiles => "Icon.Options",
        OverlayScreen.Adjust => "Icon.Monitor",
        OverlayScreen.Windows => "Icon.Windows",
        OverlayScreen.Shortcuts => "Icon.Keyboard",
        OverlayScreen.Control => "Icon.Controller",
        OverlayScreen.Problem => "Icon.Shield",
        _ => "Icon.Home",
    };

    private void AddHeader(string title, OverlayView view, string? subtitle = null)
    {
        var heading = Block(title, FS.Title, _text, bold: true, margin: Mar(24, 16, 24, 0));
        heading.FontFamily = (System.Windows.Media.FontFamily)FindResource("Font.Display");
        PanelHost.Children.Add(heading);
        if (subtitle is { Length: > 0 })
        {
            PanelHost.Children.Add(Block(subtitle, FS.Body, _dim, margin: Mar(24, 4, 24, 0)));
        }

        PanelHost.Children.Add(new Border { Height = Sp(16) });
        AddChips(view);
    }

    private void AddNote(OverlayView view)
    {
        if (view.Note is { Length: > 0 } note)
        {
            PanelHost.Children.Add(BuildNote(note, view.NoteKind));
        }
    }

    /// <summary>What did not work at the start of the stream (PV10), above the open game and the actions. The panel does
    /// not scroll, so past <see cref="StartNoteLines"/> lines it ends in an ellipsis instead of pushing the actions out;
    /// the log has every item.</summary>
    private void AddStartNote(string? note)
    {
        if (note is not { Length: > 0 })
        {
            return;
        }

        var card = BuildNote(note, OverlayNoteKind.Warn);
        card.Tag = StartNoteTag;
        card.Margin = Mar(24, 0, 24, 16);
        if (card.Child is TextBlock text)
        {
            text.TextTrimming = TextTrimming.CharacterEllipsis;
            text.MaxHeight = Math.Ceiling(StartNoteLines * FontFamily.LineSpacing * text.FontSize);
        }

        PanelHost.Children.Add(card);
    }

    private Border BuildRow(OverlayItem item, OverlayModel model, OverlayView view)
    {
        if (item == OverlayItem.OpenRtss)
        {
            return BuildRtssRow(model);
        }

        bool available = model.IsAvailable(item);
        bool selected = model.Selected == item;

        var texts = new StackPanel();
        texts.Children.Add(Block(Text("Overlay.Item." + item), FS.Item, _text, bold: true));
        texts.Children.Add(Block(Description(item, model, view), FS.Body, _dim));

        var content = new DockPanel();
        // Restore is only unavailable once it was done, and End session says why under its name: neither is something to come.
        if (!available && item is not (OverlayItem.Restore or OverlayItem.EndSession))
        {
            var badge = Badge(Text("Overlay.Soon"), _info, new Thickness(0));
            DockPanel.SetDock(badge, Dock.Right);
            content.Children.Add(badge);
        }

        content.Children.Add(texts);

        return RowCard(content, selected, available, ItemIcon(item), danger: item is OverlayItem.CloseGame or OverlayItem.EndSession or OverlayItem.Restore);
    }

    /// <summary>"Close the game" says which game when the overlay knows it; "End session" says why it cannot work.</summary>
    private string Description(OverlayItem item, OverlayModel model, OverlayView view) => item switch
    {
        OverlayItem.CloseGame when view.NowPlaying?.Game is { Name: var game } => game,
        OverlayItem.EndSession when model.Restored => Text("Overlay.Item.EndSession.Restored"),
        OverlayItem.EndSession when model.CanEndSession == false => Text("Overlay.Item.EndSession.Unavailable"),
        _ => Text("Overlay.Item." + item + ".Description"),
    };

    private static string ItemIcon(OverlayItem item) => item switch
    {
        OverlayItem.BackToPlaynite => "Icon.Library",
        OverlayItem.CloseGame => "Icon.Power",
        OverlayItem.EndSession => "Icon.Tv",
        OverlayItem.Package => "Icon.Log",
        OverlayItem.MarkProblem => "Icon.Shield",
        _ => "Icon.History",
    };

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

    private Border BuildNote(string note, OverlayNoteKind kind)
    {
        var accent = kind switch
        {
            OverlayNoteKind.Ok => _ok,
            OverlayNoteKind.Warn => _warn,
            _ => _line,
        };

        return new Border
        {
            Margin = Mar(24, 8, 24, 0),
            Padding = Mar(16, 12, 16, 12),
            Background = _surface,
            BorderBrush = accent,
            BorderThickness = (Thickness)FindResource("Line.Thickness"),
            CornerRadius = Rad("Radius.Large"),
            Child = Block(note, FS.Body, _dim),
        };
    }

    /// <summary>The hints of a screen with quick actions, in the footer: nothing while a question is up or an action runs.</summary>
    private WrapPanel BuildFooter(OverlayModel model, OverlayView view)
    {
        var hints = Hints();
        if (model.Confirming || model.ConfirmingCloseGame || model.ConfirmingEndSession || view.Busy)
        {
            return hints;
        }

        if (model.Selected is not null)
        {
            hints.Children.Add(Hint("A", _ok, Text(model.Selected == OverlayItem.OpenRtss ? "Overlay.Hint.OpenRtss" : "Overlay.Hint.Select")));
        }

        hints.Children.Add(Hint("B", _danger, Text(model.Screen == OverlayScreen.Home ? "Overlay.Hint.Close" : "Overlay.Hint.Back")));
        return hints;
    }

    private WrapPanel Hints() => new() { Margin = Mar(24, 16, 24, 8) };

    /// <summary>Puts the hints in the bar pinned to the bottom of the panel.</summary>
    private void SetFooter(WrapPanel hints)
    {
        if (_tabHintsOn && hints.Children.Count > 0)
        {
            hints.Children.Insert(0, TabsHint());
        }

        FooterHost.Child = hints;
    }

    /// <summary>The LB and RB caps and "Tabs": the first hint of every footer where the tabs answer.</summary>
    private StackPanel TabsHint()
    {
        var row = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = Mar(0, 0, 16, 8) };
        row.Children.Add(PadCap("LB", _dim, Mar(0, 0, 4, 0)));
        row.Children.Add(PadCap("RB", _dim, Mar(0, 0, 8, 0)));
        row.Children.Add(Center(Block(Text("Overlay.Hint.Tabs"), FS.Body, _dim)));
        return row;
    }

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

        ConfirmLayer.Visibility = model.Confirming ? Visibility.Visible : Visibility.Collapsed;
        if (!model.Confirming)
        {
            return;
        }

        ShowConfirm("Icon.History", Br("Brush.WarnTint"), _warn, Text("Overlay.Confirm.Title"), Text("Overlay.Confirm.Text"), null, Text("Overlay.Confirm.Ok"), Text("Overlay.Confirm.Cancel"));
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

    private static TextBlock Center(TextBlock block)
    {
        block.VerticalAlignment = System.Windows.VerticalAlignment.Center;
        return block;
    }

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

    private string Text(string key) => TryFindResource(key) as string ?? key;

    private TextBlock Block(string text, FS size, Brush color, bool bold = false, Thickness? margin = null) => new()
    {
        Text = text,
        FontSize = Size(size),
        Foreground = color,
        FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
        TextWrapping = TextWrapping.Wrap,
        Margin = margin ?? new Thickness(0),
    };
}

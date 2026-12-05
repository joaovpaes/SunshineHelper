using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using SunshineHelper.App.Services;
using SunshineHelper.Application.Controller;

namespace SunshineHelper.App;

/// <summary>The kind of the line under the list, which sets its color.</summary>
internal enum OverlayNoteKind
{
    None,
    Info,
    Ok,
    Warn,
}

/// <summary>What the overlay shows besides the menu: the status line, the note, and the name of
/// the profile in use (with whether it was adjusted by hand) for the Adjust screen.</summary>
internal sealed record OverlayView(
    string StatusText,
    bool StatusIdle,
    string? Note,
    OverlayNoteKind NoteKind,
    bool Busy,
    string? ActiveProfileName = null,
    bool Adjusted = false);

/// <summary>
/// The overlay window (docs/adr/0015-overlay-pelo-controle.md, PR F): a dark panel on the right
/// third of the main screen, always on top, over a dimmed screen. It has no buttons of its own:
/// the controller moves through it (see <see cref="OverlayHost"/>), so it never needs the focus
/// to work. Everything is drawn from an <see cref="OverlayModel"/> on each change.
/// </summary>
public partial class OverlayWindow : Window, IOverlaySurface
{
    private const double BaseHeight = 1080;
    private const double PanelBaseWidth = 640;

    /// <summary>The name shown for a program in the questions (the game's name in Playnite when
    /// the extension tells it, else the process name).</summary>
    internal Func<string?, string> DisplayName { get; set; } = name => name ?? string.Empty;

    private static readonly System.Windows.Media.SolidColorBrush _surface = Rgb("#10151F");
    private static readonly System.Windows.Media.SolidColorBrush _surfaceRaised = Rgb("#161C28");
    private static readonly System.Windows.Media.SolidColorBrush _line = Rgb("#232B3A");
    private static readonly System.Windows.Media.SolidColorBrush _text = Rgb("#E8ECF4");
    private static readonly System.Windows.Media.SolidColorBrush _dim = Rgb("#98A2B5");
    private static readonly System.Windows.Media.SolidColorBrush _accent = Rgb("#5A97FF");
    private static readonly System.Windows.Media.SolidColorBrush _accentTint = Rgb("#082554");
    private static readonly System.Windows.Media.SolidColorBrush _ok = Rgb("#3DDC97");
    private static readonly System.Windows.Media.SolidColorBrush _warn = Rgb("#FFB020");
    private static readonly System.Windows.Media.SolidColorBrush _danger = Rgb("#FF5C6C");
    private static readonly System.Windows.Media.SolidColorBrush _ground = Rgb("#05070B");

    public OverlayWindow()
    {
        InitializeComponent();

        // The main screen, in device-independent units.
        Left = 0;
        Top = 0;
        Width = SystemParameters.PrimaryScreenWidth;
        Height = SystemParameters.PrimaryScreenHeight;

        // Designed for a 1080p-high screen; a smaller or bigger screen scales it.
        double scale = Math.Clamp(Height / BaseHeight, 0.6, 2.5);
        PanelBorder.Width = Math.Min(Width, PanelBaseWidth * scale);
        PanelHost.LayoutTransform = new System.Windows.Media.ScaleTransform(scale, scale);
        ConfirmLayer.LayoutTransform = new System.Windows.Media.ScaleTransform(scale, scale);
    }

    /// <summary>The window's handle, to give it the focus. Created on first use.</summary>
    internal nint Handle => new WindowInteropHelper(this).EnsureHandle();

    nint IOverlaySurface.Handle => Handle;

    void IOverlaySurface.Open(bool takeFocus) => Open(takeFocus);

    void IOverlaySurface.Render(OverlayModel model, OverlayView view) => Render(model, view);

    void IOverlaySurface.Close() => Close();

    /// <summary>Shows the window. With <paramref name="takeFocus"/> false it opens without being
    /// activated, so the game keeps the focus.</summary>
    internal void Open(bool takeFocus)
    {
        ShowActivated = takeFocus;
        Show();
    }

    /// <summary>Draws the screen on show and the question from the model.</summary>
    internal void Render(OverlayModel model, OverlayView view)
    {
        PanelHost.Children.Clear();
        PanelHost.Children.Add(BuildStatus(view));

        switch (model.Screen)
        {
            case OverlayScreen.Profiles when model.Profiles is { } profiles:
                RenderProfiles(profiles, view);
                break;
            case OverlayScreen.Adjust when model.Adjust is { } adjust:
                RenderAdjust(adjust, view);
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
            default:
                RenderHome(model, view);
                break;
        }

        RenderConfirm(model);
    }

    private void RenderHome(OverlayModel model, OverlayView view)
    {
        AddHeader(Text("Overlay.Title"), Text("Overlay.Subtitle"));

        foreach (var item in OverlayModel.Items)
        {
            PanelHost.Children.Add(BuildRow(item, model));
        }

        AddNote(view);
        PanelHost.Children.Add(BuildFooter(model, view));
    }

    private void RenderProfiles(ProfilesModel profiles, OverlayView view)
    {
        AddHeader(Text("Overlay.Profiles.Title"), Text("Overlay.Profiles.Subtitle"));

        var entries = profiles.Entries;
        if (entries.Count == 0)
        {
            PanelHost.Children.Add(BuildNote(Text("Overlay.Profiles.None"), OverlayNoteKind.Info));
        }

        for (int i = 0; i < entries.Count; i++)
        {
            PanelHost.Children.Add(BuildProfileRow(entries[i], i == profiles.SelectedIndex));
        }

        AddNote(view);

        var hints = new WrapPanel { Margin = new Thickness(32, 24, 32, 20) };
        if (!view.Busy)
        {
            hints.Children.Add(Hint("↕", _dim, Text("Overlay.Hint.Move")));
            if (entries.Count > 0)
            {
                hints.Children.Add(Hint("A", _ok, Text("Overlay.Hint.Apply")));
            }

            hints.Children.Add(Hint("B", _danger, Text("Overlay.Hint.Back")));
        }

        PanelHost.Children.Add(FooterBar(hints));
    }

    private void RenderShortcuts(ShortcutsModel shortcuts, OverlayView view)
    {
        AddHeader(Text("Overlay.Shortcuts.Title"), Text("Overlay.Shortcuts.Subtitle"));

        if (shortcuts.Shortcuts.Count == 0)
        {
            PanelHost.Children.Add(BuildNote(Text("Overlay.Shortcuts.None"), OverlayNoteKind.Info));
        }

        for (int i = 0; i < shortcuts.Shortcuts.Count; i++)
        {
            PanelHost.Children.Add(BuildShortcutRow(shortcuts.Shortcuts[i], i == shortcuts.SelectedIndex));
        }

        AddNote(view);

        var hints = new WrapPanel { Margin = new Thickness(32, 24, 32, 20) };
        hints.Children.Add(Hint("↕", _dim, Text("Overlay.Hint.Move")));
        if (shortcuts.Shortcuts.Count > 0)
        {
            hints.Children.Add(Hint("A", _ok, Text("Overlay.Hint.Send")));
        }

        hints.Children.Add(Hint("B", _danger, Text("Overlay.Hint.Back")));
        PanelHost.Children.Add(FooterBar(hints));
    }

    private static Border BuildShortcutRow(Domain.Settings.KeyShortcut shortcut, bool selected)
    {
        var keys = Block(shortcut.KeysText(), 22, _accent, bold: true);
        keys.VerticalAlignment = System.Windows.VerticalAlignment.Center;

        var content = new DockPanel();
        DockPanel.SetDock(keys, Dock.Right);
        content.Children.Add(keys);
        content.Children.Add(Block(Services.ShortcutNames.Of(shortcut), 24, _text));

        return RowCard(content, selected, available: true);
    }

    private void RenderAdjust(AdjustModel adjust, OverlayView view)
    {
        string inUse = view.ActiveProfileName is { } name
            ? Fill(view.Adjusted ? "Overlay.Adjust.InUseAdjusted" : "Overlay.Adjust.InUse", name)
            : Text("Overlay.Adjust.InUseNone");
        AddHeader(Text("Overlay.Adjust.Title"), Text("Overlay.Adjust.Subtitle"));
        PanelHost.Children.Add(Block(inUse, 17, _dim, margin: new Thickness(32, 0, 32, 12)));

        AddAdjustRow(adjust, AdjustField.Resolution, "Overlay.Adjust.Resolution", ResolutionText(adjust.PendingResolution));
        AddAdjustRow(adjust, AdjustField.Hdr, "Overlay.Adjust.Hdr", HdrText(adjust.PendingHdr));
        AddAdjustRow(adjust, AdjustField.FpsLimit, "Overlay.Adjust.Fps", FpsText(adjust.PendingFpsLimit));

        AddNote(view);

        var hints = new WrapPanel { Margin = new Thickness(32, 24, 32, 20) };
        if (!view.Busy)
        {
            hints.Children.Add(Hint("↕", _dim, Text("Overlay.Hint.Move")));
            hints.Children.Add(Hint("↔", _dim, Text("Overlay.Hint.Change")));
            if (adjust.HasPending)
            {
                hints.Children.Add(Hint("A", _ok, Text("Overlay.Hint.Apply")));
            }

            hints.Children.Add(Hint("Y", _warn, Text("Overlay.Hint.BackToProfile")));

            // X is dimmed while it cannot work; pressing it says why.
            var save = Hint("X", _accent, Text("Overlay.Hint.SaveProfile"));
            if (adjust.SaveBlock != AdjustSaveBlock.None)
            {
                save.Opacity = 0.35;
            }

            hints.Children.Add(save);
            hints.Children.Add(Hint("B", _danger, Text("Overlay.Hint.Back")));
        }

        PanelHost.Children.Add(FooterBar(hints));
    }

    private void AddHeader(string title, string subtitle)
    {
        PanelHost.Children.Add(Block(title, 34, _text, bold: true, margin: new Thickness(32, 22, 32, 0)));
        PanelHost.Children.Add(Block(subtitle, 17, _dim, margin: new Thickness(32, 4, 32, 14)));
    }

    private void AddNote(OverlayView view)
    {
        if (view.Note is { Length: > 0 } note)
        {
            PanelHost.Children.Add(BuildNote(note, view.NoteKind));
        }
    }

    private void AddAdjustRow(AdjustModel adjust, AdjustField field, string labelKey, string valueText)
    {
        bool selected = adjust.Selected == field;
        bool pending = adjust.IsPending(field);

        var label = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = System.Windows.VerticalAlignment.Center };
        label.Children.Add(Block(Text(labelKey), 24, _text));
        if (pending)
        {
            label.Children.Add(Badge(Text("Overlay.Adjust.Pending"), _warn, new Thickness(12, 0, 0, 0)));
        }

        var value = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = System.Windows.VerticalAlignment.Center };
        value.Children.Add(Arrow("‹", adjust.CanStep(field, -1)));
        var valueBlock = Block(valueText, 22, pending ? _warn : _text, bold: true, margin: new Thickness(10, 0, 10, 0));
        valueBlock.MinWidth = 170;
        valueBlock.TextAlignment = TextAlignment.Center;
        value.Children.Add(valueBlock);
        value.Children.Add(Arrow("›", adjust.CanStep(field, 1)));

        var content = new DockPanel();
        DockPanel.SetDock(value, Dock.Right);
        content.Children.Add(value);
        content.Children.Add(label);

        PanelHost.Children.Add(RowCard(content, selected, available: true));
    }

    private Border BuildProfileRow(ProfileEntry entry, bool selected)
    {
        var texts = new StackPanel();
        texts.Children.Add(Block(entry.Profile.Name, 24, _text));
        texts.Children.Add(Block(Summary(entry.Profile), 16, _dim));

        var tags = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = System.Windows.VerticalAlignment.Center };
        if (entry.IsActive)
        {
            tags.Children.Add(Badge(Text("Overlay.Profiles.Active"), _ok, new Thickness(8, 0, 0, 0)));
        }

        if (entry.IsForThisDevice)
        {
            tags.Children.Add(Badge(Text("Overlay.Profiles.ForDevice"), _accent, new Thickness(8, 0, 0, 0)));
        }

        var content = new DockPanel();
        DockPanel.SetDock(tags, Dock.Right);
        content.Children.Add(tags);
        content.Children.Add(texts);

        return RowCard(content, selected, available: true);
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

    private static Border Badge(string text, System.Windows.Media.Brush color, Thickness margin) => new()
    {
        Margin = margin,
        Padding = new Thickness(10, 3, 10, 3),
        CornerRadius = new CornerRadius(99),
        BorderBrush = color,
        BorderThickness = new Thickness(1),
        VerticalAlignment = System.Windows.VerticalAlignment.Center,
        Child = Block(text, 13, color, bold: true),
    };

    private static TextBlock Arrow(string glyph, bool enabled)
    {
        var arrow = Block(glyph, 30, _dim);
        arrow.Opacity = enabled ? 1 : 0.2;
        arrow.VerticalAlignment = System.Windows.VerticalAlignment.Center;
        return arrow;
    }

    private static System.Windows.Media.SolidColorBrush Rgb(string hex) =>
        new((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex));

    private string Text(string key) => TryFindResource(key) as string ?? key;

    private static TextBlock Block(string text, double size, System.Windows.Media.Brush color, bool bold = false, Thickness? margin = null) => new()
    {
        Text = text,
        FontSize = size,
        Foreground = color,
        FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
        TextWrapping = TextWrapping.Wrap,
        Margin = margin ?? new Thickness(0),
    };

    private static Border BuildStatus(OverlayView view)
    {
        var dot = new Border
        {
            Width = 12,
            Height = 12,
            CornerRadius = new CornerRadius(6),
            Background = view.StatusIdle ? _dim : _ok,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 12, 0),
        };
        var text = Block(view.StatusText, 17, _dim);

        var row = new DockPanel();
        DockPanel.SetDock(dot, Dock.Left);
        row.Children.Add(dot);
        row.Children.Add(text);

        return new Border
        {
            Margin = new Thickness(32, 28, 32, 0),
            Padding = new Thickness(16, 12, 16, 12),
            Background = _surface,
            BorderBrush = _line,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Child = row,
        };
    }

    private Border BuildRow(OverlayItem item, OverlayModel model)
    {
        bool available = model.IsAvailable(item);
        bool selected = model.Selected == item;

        var name = Block(Text("Overlay.Item." + item), 24, _text);
        var description = Block(Text("Overlay.Item." + item + ".Description"), 16, _dim);
        var texts = new StackPanel();
        texts.Children.Add(name);
        texts.Children.Add(description);

        var content = new DockPanel();
        if (!available)
        {
            var badge = new Border
            {
                Background = _accentTint,
                CornerRadius = new CornerRadius(99),
                Padding = new Thickness(10, 3, 10, 3),
                VerticalAlignment = System.Windows.VerticalAlignment.Center,
                Child = Block(Text("Overlay.Soon"), 13, _accent, bold: true),
            };
            DockPanel.SetDock(badge, Dock.Right);
            content.Children.Add(badge);
        }

        content.Children.Add(texts);

        return RowCard(content, selected, available);
    }

    private static Border RowCard(UIElement content, bool selected, bool available) => new()
    {
        Margin = new Thickness(32, 0, 32, 8),
        Padding = new Thickness(20, 12, 20, 12),
        Background = selected ? _surfaceRaised : _surface,
        BorderBrush = selected ? _accent : System.Windows.Media.Brushes.Transparent,
        BorderThickness = selected ? new Thickness(6, 1, 1, 1) : new Thickness(1),
        CornerRadius = new CornerRadius(10),
        Opacity = available ? 1 : 0.45,
        Child = content,
    };

    private static Border BuildNote(string note, OverlayNoteKind kind)
    {
        var accent = kind switch
        {
            OverlayNoteKind.Ok => _ok,
            OverlayNoteKind.Warn => _warn,
            _ => _line,
        };

        return new Border
        {
            Margin = new Thickness(32, 8, 32, 0),
            Padding = new Thickness(16, 12, 16, 12),
            Background = _ground,
            BorderBrush = accent,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Child = Block(note, 17, _dim),
        };
    }

    private Border BuildFooter(OverlayModel model, OverlayView view)
    {
        var hints = new WrapPanel { Margin = new Thickness(32, 24, 32, 20) };
        if (model.Confirming || view.Busy)
        {
            // The question has its own hints; while it works, nothing is offered.
            return new Border { Child = hints };
        }

        hints.Children.Add(Hint("↕", _dim, Text("Overlay.Hint.Move")));
        if (model.Selected is not null)
        {
            hints.Children.Add(Hint("A", _ok, Text("Overlay.Hint.Select")));
        }

        hints.Children.Add(Hint("B", _danger, Text("Overlay.Hint.Close")));

        return FooterBar(hints);
    }

    private static Border FooterBar(WrapPanel hints) => new()
    {
        Margin = new Thickness(0, 16, 0, 0),
        Background = Rgb("#0A0E15"),
        BorderBrush = _line,
        BorderThickness = new Thickness(0, 1, 0, 0),
        Child = hints,
    };

    private void RenderConfirm(OverlayModel model)
    {
        if (RenderWindowsConfirm(model) || RenderSaveConfirm(model))
        {
            return;
        }

        ConfirmLayer.Visibility = model.Confirming ? Visibility.Visible : Visibility.Collapsed;
        if (!model.Confirming)
        {
            return;
        }

        var hints = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
        hints.Children.Add(Hint("A", _ok, Text("Overlay.Confirm.Ok")));
        hints.Children.Add(Hint("B", _danger, Text("Overlay.Confirm.Cancel")));

        var card = new StackPanel();
        card.Children.Add(Block(Text("Overlay.Confirm.Title"), 28, _text, bold: true));
        card.Children.Add(Block(Text("Overlay.Confirm.Text"), 19, _dim, margin: new Thickness(0, 8, 0, 0)));
        card.Children.Add(hints);
        ConfirmCard.Child = card;
    }

    /// <summary>A button cap (the color of the real button) and what it does.</summary>
    private static StackPanel Hint(string cap, System.Windows.Media.Brush color, string label)
    {
        var circle = new Border
        {
            MinWidth = 32,
            Height = 32,
            CornerRadius = new CornerRadius(16),
            Background = color,
            Margin = new Thickness(0, 0, 8, 0),
            Child = new TextBlock
            {
                Text = cap,
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Foreground = _ground,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = System.Windows.VerticalAlignment.Center,
            },
        };

        var row = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 0, 22, 0) };
        row.Children.Add(circle);
        row.Children.Add(new TextBlock { Text = label, FontSize = 17, Foreground = _dim, VerticalAlignment = System.Windows.VerticalAlignment.Center });
        return row;
    }
}

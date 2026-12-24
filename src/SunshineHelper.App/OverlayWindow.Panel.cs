using System.Windows;
using System.Windows.Controls;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using Brush = System.Windows.Media.Brush;

namespace SunshineHelper.App;

/// <summary>What every tab of the panel has around its rows: the row of tabs, the line of the stream, the title, the chips, the
/// notes and the hints at the bottom.</summary>
public partial class OverlayWindow
{
    /// <summary>Marks what did not work at the start of the stream (the tests find it by it).</summary>
    internal const string StartNoteTag = "overlay-start-note";

    /// <summary>Resolution, HDR and FPS refused at once take 9 lines on a 16:10 screen.</summary>
    private const int StartNoteLines = 10;

    private bool _tabHintsOn;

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
}

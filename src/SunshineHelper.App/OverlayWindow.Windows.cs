using System.Windows;
using System.Windows.Controls;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.App;

/// <summary>The overlay's Windows screen (docs/adr/0021-tela-janelas-do-overlay.md): the windows
/// like Alt+Tab, with A to bring one to the front, X to close it and Y to end its program.</summary>
public partial class OverlayWindow
{
    /// <summary>How many lines fit on the panel; the list scrolls around the selected one.</summary>
    private const int WindowRowsShown = 8;

    private static readonly WindowTags[] _tagOrder =
    [
        WindowTags.Elevated,
        WindowTags.Minimized,
        WindowTags.Launcher,
        WindowTags.Protected,
        WindowTags.StartedBeforeSession,
        WindowTags.Unknown,
    ];

    private void RenderWindows(WindowsModel windows, OverlayView view)
    {
        AddHeader(Text("Overlay.Windows.Title"), view);

        var list = windows.Windows;
        if (list.Count == 0)
        {
            PanelHost.Children.Add(BuildNote(Text("Overlay.Windows.None"), OverlayNoteKind.Info));
        }

        int first = Math.Clamp(windows.SelectedIndex - (WindowRowsShown / 2), 0, Math.Max(0, list.Count - WindowRowsShown));
        int last = Math.Min(list.Count, first + WindowRowsShown);
        if (first > 0)
        {
            PanelHost.Children.Add(Block("▲", FS.Body, _dim, margin: Mar(24, 0, 24, 4)));
        }

        for (int i = first; i < last; i++)
        {
            PanelHost.Children.Add(BuildWindowRow(windows, list[i], i == windows.SelectedIndex, view.FrozenProcess));
        }

        if (last < list.Count)
        {
            PanelHost.Children.Add(Block("▼", FS.Body, _dim, margin: Mar(24, 0, 24, 4)));
        }

        if (windows.Refused != WindowActionBlock.None)
        {
            PanelHost.Children.Add(BuildNote(Text("Overlay.Windows.Block." + windows.Refused), OverlayNoteKind.Warn));
        }
        else
        {
            AddNote(view);
        }

        var hints = Hints();
        if (!view.Busy)
        {
            if (windows.Selected is { } selected)
            {
                hints.Children.Add(Hint("A", _ok, Text("Overlay.Hint.BringToFront")));
                var close = Hint("X", _info, Text("Overlay.Hint.CloseWindow"));
                close.Opacity = windows.CanDo(WindowAction.Close, selected) ? 1 : 0.35;
                hints.Children.Add(close);
                var end = Hint("Y", _warn, Text("Overlay.Hint.EndProgram"));
                end.Opacity = windows.CanDo(WindowAction.End, selected) ? 1 : 0.35;
                hints.Children.Add(end);
            }

            hints.Children.Add(Hint("B", _danger, Text("Overlay.Hint.Back")));
        }

        SetFooter(hints);
    }

    private Border BuildWindowRow(WindowsModel windows, DesktopWindow window, bool selected, ProcessIdentity? pausedGame)
    {
        WindowTags tags = windows.TagsOf(window);
        var look = WindowRowLook.Of(window, tags, pausedGame);

        var texts = new StackPanel();
        texts.Children.Add(Trimmed(Block(window.Title, FS.Item, _text, bold: true)));
        string program = window.Process is { } process ? process.Name + ".exe" : Text("Overlay.Windows.UnknownProgram");
        texts.Children.Add(Trimmed(Block(program, FS.Body, _dim)));

        var badges = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = System.Windows.VerticalAlignment.Center };
        if (look.Frozen)
        {
            badges.Children.Add(Badge(Text("Overlay.Windows.Tag.Frozen"), _info, Mar(8, 0, 0, 0)));
        }

        foreach (WindowTags tag in _tagOrder)
        {
            if ((tags & tag) != 0)
            {
                var color = tag is WindowTags.Elevated or WindowTags.Protected ? _warn : _dim;
                badges.Children.Add(Badge(Text("Overlay.Windows.Tag." + tag), color, Mar(8, 0, 0, 0)));
            }
        }

        // The badges stay whole on the right; a long title is what gives way.
        var content = new DockPanel();
        DockPanel.SetDock(badges, Dock.Right);
        content.Children.Add(badges);
        content.Children.Add(texts);

        string icon = look.Kind switch
        {
            WindowKind.Game => "Icon.Play",
            WindowKind.Launcher => "Icon.Library",
            WindowKind.Administrator => "Icon.Shield",
            _ => "Icon.Windows",
        };
        return RowCard(content, selected, available: true, icon);
    }

    private static TextBlock Trimmed(TextBlock block)
    {
        block.TextWrapping = TextWrapping.NoWrap;
        block.TextTrimming = TextTrimming.CharacterEllipsis;
        return block;
    }

    /// <summary>The question before X and Y: only A Confirm and B Cancel (docs/adr/0015).</summary>
    private bool RenderWindowsConfirm(OverlayModel model)
    {
        if (model.Screen != OverlayScreen.Windows || model.Windows is not { Confirming: { } action, Target: { } target })
        {
            return false;
        }

        string program = target.Process is { } identity ? DisplayName(identity.Name) : Text("Overlay.Windows.UnknownProgram");
        bool close = action == WindowAction.Close;
        string text = close ? "Overlay.Windows.Confirm.CloseText"
            : model.Windows.ConfirmsOpenedBefore ? "Overlay.Windows.Confirm.EndOpenedBeforeText"
            : "Overlay.Windows.Confirm.EndText";
        ShowConfirm(
            "Icon.Power",
            Br("Brush.DangerTint"),
            _danger,
            Fill(close ? "Overlay.Windows.Confirm.Close" : "Overlay.Windows.Confirm.End", program),
            Text(text),
            null,
            Text("Overlay.Confirm.Confirm"),
            Text("Overlay.Confirm.Cancel"));
        return true;
    }
}

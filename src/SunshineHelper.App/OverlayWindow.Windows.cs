using System.Windows.Controls;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Overlay;

namespace SunshineHelper.App;

/// <summary>The overlay's Windows screen (docs/adr/0021-tela-janelas-do-overlay.md): the windows
/// like Alt+Tab, with A to bring one to the front, X to close it and Y to end its program.</summary>
public partial class OverlayWindow
{
    /// <summary>How many lines fit on the panel; the list scrolls around the selected one.</summary>
    private const int WindowRowsShown = 8;

    private const int MaxTitleShown = 60;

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
            PanelHost.Children.Add(BuildWindowRow(windows, list[i], i == windows.SelectedIndex));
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
            hints.Children.Add(Hint("↕", _dim, Text("Overlay.Hint.Move")));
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

    private Border BuildWindowRow(WindowsModel windows, DesktopWindow window, bool selected)
    {
        string title = window.Title.Length > MaxTitleShown ? window.Title[..(MaxTitleShown - 1)] + "…" : window.Title;
        var texts = new StackPanel();
        texts.Children.Add(Block(title, FS.Item, _text));
        texts.Children.Add(Block(window.Process?.Name ?? Text("Overlay.Windows.UnknownProgram"), FS.Body, _dim));

        var badges = new WrapPanel { Margin = Mar(0, 4, 0, 0) };
        WindowTags tags = windows.TagsOf(window);
        foreach (WindowTags tag in _tagOrder)
        {
            if ((tags & tag) != 0)
            {
                badges.Children.Add(Badge(Text("Overlay.Windows.Tag." + tag), tag == WindowTags.Protected || tag == WindowTags.Launcher ? _warn : _dim, Mar(0, 0, 8, 0)));
            }
        }

        if (badges.Children.Count > 0)
        {
            texts.Children.Add(badges);
        }

        return RowCard(texts, selected, available: true, (windows.TagsOf(window) & WindowTags.Elevated) != 0 ? "Icon.Shield" : "Icon.Windows");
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
        ShowConfirm(
            "Icon.Power",
            Br("Brush.DangerTint"),
            _danger,
            Fill(close ? "Overlay.Windows.Confirm.Close" : "Overlay.Windows.Confirm.End", program),
            Text(close ? "Overlay.Windows.Confirm.CloseText" : "Overlay.Windows.Confirm.EndText"),
            null,
            Text("Overlay.Confirm.Confirm"),
            Text("Overlay.Confirm.Cancel"));
        return true;
    }
}

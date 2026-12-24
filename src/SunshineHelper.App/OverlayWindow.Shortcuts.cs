using System.Windows;
using System.Windows.Controls;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;

namespace SunshineHelper.App;

/// <summary>The Shortcuts tab (docs/adr/0015-overlay-pelo-controle.md, PR H): one row for each shortcut, with its keys.</summary>
public partial class OverlayWindow
{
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
}

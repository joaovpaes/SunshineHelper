using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Shortcuts;
using SunshineHelper.Domain.Keyboard;
using SunshineHelper.Domain.Settings;
using Path = System.Windows.Shapes.Path;

namespace SunshineHelper.App;

/// <summary>
/// The Shortcuts screen (docs/adr/0015-overlay-pelo-controle.md, PR H2): the list of keyboard
/// shortcuts the overlay sends, with add, edit, reorder, delete and "restore factory defaults".
/// The rules live in <see cref="ShortcutsEditor"/> and <c>SettingsValidator.ValidateShortcut</c>
/// (tested); this file only draws the list and the editor and reads one key press to record it.
/// </summary>
public partial class MainWindow
{
    /// <summary>Id of the shortcut in the editor; null while a new one is being written.</summary>
    private string? _editingShortcutId;

    private bool _loadingShortcut;
    private bool _recordingShortcutKey;

    private void LoadShortcuts()
    {
        _recordingShortcutKey = false;
        ShortcutEditor.Visibility = Visibility.Collapsed;
        ShortcutsMessage.Text = string.Empty;
        ShortcutsRestoreMessage.Text = string.Empty;
        ShortcutKeyBox.ItemsSource ??= KeyCatalog.MainKeys;
        ShowShortcutList();
    }

    private void ShowShortcutList()
    {
        var items = _host.Settings.Current.Shortcuts.Effective();
        ShortcutsList.Children.Clear();
        for (int i = 0; i < items.Count; i++)
        {
            ShortcutsList.Children.Add(BuildShortcutRow(items[i], first: i == 0, last: i == items.Count - 1));
        }

        ShortcutsEmpty.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>One row as in the prototype: icon, name over the keys, and the keys drawn on the right.</summary>
    private System.Windows.Controls.Button BuildShortcutRow(KeyShortcut shortcut, bool first, bool last)
    {
        string title = ShortcutNames.Of(shortcut, Text);

        var icon = new Path { Data = (Geometry)FindResource(shortcut.Id == "switchWindow" ? "Icon.Windows" : "Icon.Keyboard") };
        icon.SetResourceReference(Shape.FillProperty, "Brush.Info");
        var canvas = new Canvas { Width = (double)FindResource("Size.Icon"), Height = (double)FindResource("Size.Icon") };
        canvas.Children.Add(icon);
        var tile = new Border
        {
            Style = (Style)FindResource("Tile.Row"),
            Child = new Viewbox { Width = (double)FindResource("Size.NavIcon"), Height = (double)FindResource("Size.NavIcon"), Child = canvas },
        };
        DockPanel.SetDock(tile, Dock.Left);

        var caps = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = System.Windows.VerticalAlignment.Center };
        foreach (var key in shortcut.Keys)
        {
            var cap = new Border { Style = (Style)FindResource("Keycap"), Child = new TextBlock { Style = (Style)FindResource("Text.Keycap"), Text = key } };
            caps.Children.Add(cap);
        }

        DockPanel.SetDock(caps, Dock.Right);

        var texts = new StackPanel { VerticalAlignment = System.Windows.VerticalAlignment.Center };
        texts.SetResourceReference(MarginProperty, "Space.Left.4");
        texts.Children.Add(new TextBlock { Style = (Style)FindResource("Text.Strong"), Text = title });
        texts.Children.Add(new TextBlock { Style = (Style)FindResource("Text.Caption"), Text = shortcut.KeysText() });

        var content = new DockPanel();
        content.Children.Add(tile);
        content.Children.Add(caps);
        content.Children.Add(texts);

        var line = new Border { Style = (Style)FindResource("Row"), Child = content };
        if (first)
        {
            line.BorderThickness = default;
        }

        // The card already gives the room above the first row and below the last one.
        if (first || last)
        {
            line.Padding = (Thickness)FindResource("Pad.Row");
            line.Padding = new Thickness(0, first ? 0 : line.Padding.Top, 0, last ? 0 : line.Padding.Bottom);
        }

        var row = new System.Windows.Controls.Button { Style = (Style)FindResource("Button.Row"), Content = line };
        AutomationProperties.SetName(row, title);
        row.Click += (_, _) => OpenShortcutEditor(shortcut);
        return row;
    }

    private void OnAddShortcut(object sender, RoutedEventArgs e)
    {
        if (_host.Settings.Current.Shortcuts.Effective().Count >= ShortcutsSettings.MaxItems)
        {
            ShortcutsMessage.Text = string.Format(CultureInfo.CurrentCulture, Text("Shortcuts.Error.TooMany"), ShortcutsSettings.MaxItems);
            return;
        }

        OpenShortcutEditor(null);
    }

    /// <summary>Opens the editor for an existing shortcut, or for a new one when it is null.</summary>
    private void OpenShortcutEditor(KeyShortcut? shortcut)
    {
        _editingShortcutId = shortcut?.Id;
        _recordingShortcutKey = false;
        ShortcutsMessage.Text = string.Empty;
        ShortcutEditorError.Text = string.Empty;

        _loadingShortcut = true;
        ShortcutNameBox.Text = shortcut is null ? string.Empty : ShortcutNames.Of(shortcut, Text);
        var keys = shortcut?.Keys ?? Array.Empty<string>();
        ShortcutCtrlBox.IsChecked = keys.Contains("Ctrl");
        ShortcutAltBox.IsChecked = keys.Contains("Alt");
        ShortcutShiftBox.IsChecked = keys.Contains("Shift");
        ShortcutWinBox.IsChecked = keys.Contains("Win");
        ShortcutKeyBox.SelectedItem = keys.FirstOrDefault(key => !KeyCatalog.IsModifier(key));
        _loadingShortcut = false;

        ShortcutRecordButton.SetResourceReference(ContentControl.ContentProperty, "Shortcuts.Editor.Record");
        UpdateShortcutPreview();
        ShortcutEditActions.Visibility = shortcut is null ? Visibility.Collapsed : Visibility.Visible;
        UpdateShortcutMoves();
        ShortcutEditor.Visibility = Visibility.Visible;
        ShortcutNameBox.Focus();
        ShortcutEditor.BringIntoView();
    }

    private void UpdateShortcutMoves()
    {
        var ids = _host.Settings.Current.Shortcuts.Effective().Select(item => item.Id).ToList();
        int index = _editingShortcutId is null ? -1 : ids.IndexOf(_editingShortcutId);
        ShortcutUpButton.IsEnabled = index > 0;
        ShortcutDownButton.IsEnabled = index >= 0 && index < ids.Count - 1;
    }

    private void OnShortcutUp(object sender, RoutedEventArgs e) => MoveEditedShortcut(-1);

    private void OnShortcutDown(object sender, RoutedEventArgs e) => MoveEditedShortcut(1);

    private void MoveEditedShortcut(int step)
    {
        if (_editingShortcutId is { } id)
        {
            _host.Fire(MoveShortcutAsync(id, step), "ui", "MoveShortcut");
        }
    }

    private void OnDeleteShortcut(object sender, RoutedEventArgs e)
    {
        if (_editingShortcutId is { } id)
        {
            _host.Fire(DeleteShortcutAsync(id), "ui", "DeleteShortcut");
        }
    }

    private void OnShortcutEditorChanged(object sender, RoutedEventArgs e)
    {
        if (!_loadingShortcut)
        {
            UpdateShortcutPreview();
        }
    }

    private IReadOnlyList<string> KeysInEditor() => ShortcutsEditor.KeysFrom(
        ShortcutCtrlBox.IsChecked == true,
        ShortcutAltBox.IsChecked == true,
        ShortcutShiftBox.IsChecked == true,
        ShortcutWinBox.IsChecked == true,
        ShortcutKeyBox.SelectedItem as string);

    private void UpdateShortcutPreview()
    {
        var keys = KeysInEditor();
        ShortcutPreview.Text = keys.Count == 0 ? "—" : string.Join(" + ", keys);
    }

    /// <summary>Toggles "press the keys": the next key pressed in the editor is read as the
    /// shortcut's main key, and the Ctrl, Alt and Shift held with it are ticked.</summary>
    private void OnRecordShortcutKey(object sender, RoutedEventArgs e)
    {
        _recordingShortcutKey = !_recordingShortcutKey;
        ShortcutRecordButton.SetResourceReference(
            ContentControl.ContentProperty,
            _recordingShortcutKey ? "Shortcuts.Editor.Recording" : "Shortcuts.Editor.Record");
        ShortcutEditorError.Text = string.Empty;
    }

    private void OnShortcutPreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (!_recordingShortcutKey)
        {
            return;
        }

        // With Alt held WPF reports the key as "System"; the real one is in SystemKey.
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
        {
            // A modifier alone: wait for the main key.
            e.Handled = true;
            return;
        }

        string? name = KeyCatalog.NameOf(KeyInterop.VirtualKeyFromKey(key));
        e.Handled = true;
        if (name is null)
        {
            ShortcutEditorError.Text = Text("Shortcuts.Error.NotAccepted");
            return;
        }

        var held = Keyboard.Modifiers;
        _loadingShortcut = true;
        ShortcutCtrlBox.IsChecked = held.HasFlag(ModifierKeys.Control);
        ShortcutAltBox.IsChecked = held.HasFlag(ModifierKeys.Alt);
        ShortcutShiftBox.IsChecked = held.HasFlag(ModifierKeys.Shift);
        ShortcutKeyBox.SelectedItem = name;
        _loadingShortcut = false;

        _recordingShortcutKey = false;
        ShortcutRecordButton.SetResourceReference(ContentControl.ContentProperty, "Shortcuts.Editor.Record");
        ShortcutEditorError.Text = string.Empty;
        UpdateShortcutPreview();
    }

    private void OnSaveShortcut(object sender, RoutedEventArgs e) => _host.Fire(OnSaveShortcutAsync(sender, e), "ui", "OnSaveShortcut");


    private async Task OnSaveShortcutAsync(object sender, RoutedEventArgs e)
    {
        string id = _editingShortcutId ?? ShortcutsEditor.NewId(_host.Settings.Current.Shortcuts.Effective());

        string typed = ShortcutNameBox.Text.Trim();
        if (ShortcutsEditor.IsFactoryId(id) && string.Equals(typed, Text("Shortcut.Factory." + id), StringComparison.Ordinal))
        {
            // Left as the factory name: keep following the language instead of storing it.
            typed = string.Empty;
        }

        string? name = ShortcutsEditor.NameToStore(typed, id, out bool missingName);
        if (missingName)
        {
            ShortcutEditorError.Text = Text("Shortcuts.Error.Name");
            return;
        }

        var keys = KeysInEditor();
        if (!keys.Any(key => !KeyCatalog.IsModifier(key)))
        {
            ShortcutEditorError.Text = Text("Shortcuts.Error.NoKey");
            return;
        }

        if (keys.Count > ShortcutsSettings.MaxKeys)
        {
            ShortcutEditorError.Text = string.Format(CultureInfo.CurrentCulture, Text("Shortcuts.Error.TooManyKeys"), ShortcutsSettings.MaxKeys);
            return;
        }

        var shortcut = new KeyShortcut { Id = id, Name = name, Keys = keys };
        var problems = SettingsValidator.ValidateShortcut(shortcut, "shortcut");
        if (problems.Count > 0)
        {
            ShortcutEditorError.Text = string.Join(" ", problems);
            return;
        }

        var list = ShortcutsEditor.Upsert(_host.Settings.Current.Shortcuts.Effective(), shortcut);
        if (await SaveShortcutListAsync(list))
        {
            ShortcutEditor.Visibility = Visibility.Collapsed;
            _recordingShortcutKey = false;
            ShortcutsMessage.Text = Text("Shortcuts.Saved");
        }
    }

    private void OnCancelShortcut(object sender, RoutedEventArgs e)
    {
        _recordingShortcutKey = false;
        ShortcutEditor.Visibility = Visibility.Collapsed;
    }

    private async Task MoveShortcutAsync(string id, int step)
    {
        var list = ShortcutsEditor.Move(_host.Settings.Current.Shortcuts.Effective(), id, step);
        if (await SaveShortcutListAsync(list))
        {
            ShortcutsMessage.Text = string.Empty;
            UpdateShortcutMoves();
        }
    }

    private async Task DeleteShortcutAsync(string id)
    {
        ShortcutEditor.Visibility = Visibility.Collapsed;
        _recordingShortcutKey = false;
        var list = ShortcutsEditor.Remove(_host.Settings.Current.Shortcuts.Effective(), id);
        if (await SaveShortcutListAsync(list))
        {
            ShortcutsMessage.Text = Text("Shortcuts.Deleted");
        }
    }

    private void OnRestoreShortcuts(object sender, RoutedEventArgs e) => _host.Fire(OnRestoreShortcutsAsync(sender, e), "ui", "OnRestoreShortcuts");


    private async Task OnRestoreShortcutsAsync(object sender, RoutedEventArgs e)
    {
        if (_host.Settings.Current.Shortcuts.IsFactory())
        {
            ShortcutsRestoreMessage.Text = Text("Shortcuts.AlreadyFactory");
            return;
        }

        var answer = System.Windows.MessageBox.Show(
            this,
            Text("Shortcuts.Restore.Confirm"),
            Text("Shortcuts.Restore.Title"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);
        if (answer != MessageBoxResult.Yes)
        {
            return;
        }

        // null Items is "the factory list": nothing of the user's is kept.
        if (await TrySaveAsync(settings => settings with { Shortcuts = new ShortcutsSettings() }))
        {
            ShortcutEditor.Visibility = Visibility.Collapsed;
            _recordingShortcutKey = false;
            ShowShortcutList();
            ShortcutsRestoreMessage.Text = Text("Shortcuts.Restored");
        }
        else
        {
            ShortcutsRestoreMessage.Text = GeneralMessage.Text;
        }
    }

    /// <summary>Saves a new list and redraws it; on a disk problem shows why and leaves the list as it was.</summary>
    private async Task<bool> SaveShortcutListAsync(IReadOnlyList<KeyShortcut> list)
    {
        bool saved = await TrySaveAsync(settings => settings with { Shortcuts = new ShortcutsSettings { Items = list } });
        if (saved)
        {
            ShowShortcutList();
        }
        else
        {
            ShortcutsMessage.Text = GeneralMessage.Text;
        }

        return saved;
    }
}

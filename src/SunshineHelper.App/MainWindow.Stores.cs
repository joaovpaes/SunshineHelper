using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Launcher;
using SunshineHelper.Domain.Transitions;
using CheckBox = System.Windows.Controls.CheckBox;
using Orientation = System.Windows.Controls.Orientation;

namespace SunshineHelper.App;

/// <summary>
/// The rows of the "Game stores" card (E24d, addendum of docs/adr/0057): what the app does with each store and, for the ones
/// it can open silently, the switch. <see cref="StoreList"/> decides; this only draws. With the main switch off the rows
/// are faded and keep the choice.
/// </summary>
public partial class MainWindow
{
    private void FillStores()
    {
        bool on = _host.Settings.Current.Features.IsEnabled(FeatureCatalog.SilentLaunchersKey);
        IReadOnlyList<StoreRow> rows = StoreList.Rows(_environment.FindStores(), _host.Settings.Current.Launcher.SilentOpen);

        StoresList.Children.Clear();
        foreach (StoreRow row in rows)
        {
            var line = new DockPanel();
            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(right, Dock.Right);
            line.Children.Add(right);
            if (row.Predicted)
            {
                right.Children.Add(StoreChip("General.Stores.Predicted", on));
            }

            right.Children.Add(row.HasSwitch ? StoreBox(row, on) : StoreChip("General.Stores.Curtain", on));

            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Opacity = StoreOpacity(on) };
            texts.Children.Add(StoreText("Text.Strong", "General.Stores.Name." + row.Launcher));
            texts.Children.Add(StoreText("Text.Caption", "General.Stores." + row.Detail));
            line.Children.Add(texts);

            var border = new Border { Child = line };
            border.SetResourceReference(StyleProperty, "Row");
            if (ReferenceEquals(row, rows[^1]))
            {
                border.SetResourceReference(Border.PaddingProperty, "Pad.RowLast");
            }

            StoresList.Children.Add(border);
        }
    }

    private double StoreOpacity(bool on) => on ? 1 : (double)FindResource("Opacity.Disabled");

    private static TextBlock StoreText(string style, string text)
    {
        var block = new TextBlock { TextWrapping = TextWrapping.Wrap };
        block.SetResourceReference(StyleProperty, style);
        block.SetResourceReference(TextBlock.TextProperty, text);
        return block;
    }

    private Border StoreChip(string text, bool on)
    {
        var chip = new Border
        {
            Child = StoreText("Text.Chip", text),
            Margin = (Thickness)FindResource("Space.Left.3"),
            VerticalAlignment = VerticalAlignment.Center,
            Opacity = StoreOpacity(on),
        };
        chip.SetResourceReference(StyleProperty, "Chip");
        return chip;
    }

    private CheckBox StoreBox(StoreRow row, bool on)
    {
        var box = new CheckBox
        {
            Tag = row.Launcher,
            IsChecked = row.On,
            IsEnabled = on && row.Installed,
            Margin = (Thickness)FindResource("Space.Left.3"),
            VerticalAlignment = VerticalAlignment.Center,
        };
        box.SetResourceReference(AutomationProperties.NameProperty, "General.Stores.Name." + row.Launcher);
        box.Checked += OnStoreChanged;
        box.Unchecked += OnStoreChanged;
        return box;
    }

    private void OnStoreChanged(object sender, RoutedEventArgs e) => _host.Fire(OnStoreChangedAsync(sender), "ui", "OnStoreChanged");

    private async Task OnStoreChangedAsync(object sender)
    {
        if (_loadingGeneral || sender is not CheckBox { Tag: CurtainLauncher launcher } box)
        {
            return;
        }

        bool wanted = box.IsChecked == true;
        if (!await TrySaveAsync(settings => settings with
        {
            Launcher = settings.Launcher with { SilentOpen = StoreList.Choose(settings.Launcher.SilentOpen, launcher, wanted) },
        }))
        {
            // The save failed: put the box back to what is really in use.
            _loadingGeneral = true;
            box.IsChecked = !wanted;
            _loadingGeneral = false;
        }
    }
}

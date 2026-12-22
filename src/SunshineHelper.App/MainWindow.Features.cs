using System.Windows;
using System.Windows.Controls;
using SunshineHelper.Domain.Features;
using CheckBox = System.Windows.Controls.CheckBox;
using Panel = System.Windows.Controls.Panel;

namespace SunshineHelper.App;

/// <summary>
/// The switch cards of the General screen (PC3 and PV0b, docs/adr/0039-processo-de-codigo.md): the main switch of "Game
/// stores" (its rows are in MainWindow.Stores.cs), "Features" (permanent preferences), "Features in testing" (launch switches not yet proven on a device) and "Debug", one check box per switch
/// of <see cref="FeatureCatalog"/> in that group. A card with no switch stays hidden; a proven launch switch shows in
/// none. Saving publishes the settings, so the change is live without a restart.
/// </summary>
public partial class MainWindow
{
    private void FillFeatures()
    {
        FillGroup(FeatureGroup.Stores, StoresPanel, StoresSwitch);
        FillStores();
        FillGroup(FeatureGroup.Preference, PreferencesPanel, PreferencesList);
        FillGroup(FeatureGroup.Testing, FeaturesPanel, FeaturesList);
        FillGroup(FeatureGroup.Debug, DebugPanel, DebugList);
    }

    private void FillGroup(FeatureGroup group, FrameworkElement panel, Panel list)
    {
        list.Children.Clear();
        var features = FeatureCatalog.InGroup(group);
        panel.Visibility = features.Count == 0 ? Visibility.Collapsed : Visibility.Visible;

        foreach (var feature in features)
        {
            var box = new CheckBox
            {
                Tag = feature.Key,
                Margin = (Thickness)FindResource("Space.Top.4"),
                IsChecked = _host.Settings.Current.Features.IsEnabled(feature.Key),
            };
            box.SetResourceReference(ContentControl.ContentProperty, feature.TextKey + ".Name");
            box.Checked += OnFeatureChanged;
            box.Unchecked += OnFeatureChanged;
            list.Children.Add(box);

            var hint = new TextBlock { Margin = (Thickness)FindResource("Space.Top.2"), TextWrapping = TextWrapping.Wrap };
            hint.SetResourceReference(FrameworkElement.StyleProperty, "Text.Dim");
            hint.SetResourceReference(TextBlock.TextProperty, feature.TextKey + ".Hint");
            list.Children.Add(hint);
        }
    }

    private void OnFeatureChanged(object sender, RoutedEventArgs e) => _host.Fire(OnFeatureChangedAsync(sender, e), "ui", "OnFeatureChanged");


    private async Task OnFeatureChangedAsync(object sender, RoutedEventArgs e)
    {
        if (_loadingGeneral || sender is not CheckBox { Tag: string key } box)
        {
            return;
        }

        bool wanted = box.IsChecked == true;
        if (!await TrySaveAsync(settings => settings with { Features = settings.Features.With(key, wanted) }))
        {
            // The save failed: put the box back to what is really in use.
            _loadingGeneral = true;
            box.IsChecked = !wanted;
            _loadingGeneral = false;
        }
        else if (key == FeatureCatalog.SilentLaunchersKey)
        {
            FillStores();
        }
    }
}

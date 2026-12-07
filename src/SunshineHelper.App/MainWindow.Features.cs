using System.Windows;
using System.Windows.Controls;
using SunshineHelper.Domain.Features;
using CheckBox = System.Windows.Controls.CheckBox;

namespace SunshineHelper.App;

/// <summary>
/// The "Recursos em teste" group of the General screen (PC3, docs/adr/0039-processo-de-codigo.md):
/// one check box per switch in <see cref="FeatureCatalog"/>. The group stays hidden while the
/// catalog is empty. Saving publishes the settings, so the change is live without a restart.
/// </summary>
public partial class MainWindow
{
    private void FillFeatures()
    {
        FeaturesList.Children.Clear();
        FeaturesPanel.Visibility = FeatureCatalog.All.Count == 0 ? Visibility.Collapsed : Visibility.Visible;

        foreach (var feature in FeatureCatalog.All)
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
            FeaturesList.Children.Add(box);

            var hint = new TextBlock { Margin = (Thickness)FindResource("Space.Top.2"), TextWrapping = TextWrapping.Wrap };
            hint.SetResourceReference(FrameworkElement.StyleProperty, "Text.Dim");
            hint.SetResourceReference(TextBlock.TextProperty, feature.TextKey + ".Hint");
            FeaturesList.Children.Add(hint);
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
    }
}

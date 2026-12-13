using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using SunshineHelper.Domain.Settings;
using Button = System.Windows.Controls.Button;
using ListBox = System.Windows.Controls.ListBox;

namespace SunshineHelper.App;

/// <summary>The profile editor's own pieces: header, tabs, the segmented choices and the
/// recent devices (protótipo, telas 11 to 16).</summary>
public partial class MainWindow
{
    private const string HdrOnTag = "On";
    private const string HdrOffTag = "Off";
    private const int RecentClientCount = 4;

    private void OnProfileTabChanged(object sender, SelectionChangedEventArgs e)
    {
        FrameworkElement[] pages = [IdentityPage, CardPage, ScreenPage, ControllerPage, BehaviorPage];
        for (int i = 0; i < pages.Length; i++)
        {
            pages[i].Visibility = i == ProfileTabs.SelectedIndex ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void ShowEditorHeader(ClientProfile? profile)
    {
        EditorTitle.SetResourceReference(TextBlock.TextProperty, profile is null ? "Profiles.Editor.New" : "Profiles.Editor.Edit");
        EditorSubtitle.Text = profile is null
            ? Text("Profiles.Editor.Subtitle.New")
            : string.Format(CultureInfo.CurrentCulture, Text("Profiles.Editor.Subtitle"), profile.Name);
    }

    /// <summary>One button per device seen lately, so its name does not have to be typed.</summary>
    private void ShowRecentClients()
    {
        RecentClients.Children.Clear();
        var devices = _host.Devices.Devices;
        if (devices.Count == 0)
        {
            return;
        }

        var label = new TextBlock { Style = (Style)FindResource("Text.Caption"), VerticalAlignment = System.Windows.VerticalAlignment.Center };
        label.SetResourceReference(MarginProperty, "Space.Chip.Wrap");
        label.SetResourceReference(TextBlock.TextProperty, "Profiles.ClientNames.Recent");
        RecentClients.Children.Add(label);

        foreach (var device in devices.Take(RecentClientCount))
        {
            var button = new Button { Style = (Style)FindResource("Button.Secondary"), Content = device.Name };
            button.SetResourceReference(MarginProperty, "Space.Chip.Wrap");
            button.SetResourceReference(MinHeightProperty, "Size.ControlSmall");
            button.SetResourceReference(PaddingProperty, "Pad.Chip");
            AutomationProperties.SetName(button, device.Name);
            button.Click += (_, _) => AddClientName(device.Name);
            RecentClients.Children.Add(button);
        }
    }

    private void AddClientName(string name)
    {
        var names = ProfileForm.ParseClientNames(ProfileClientsBox.Text);
        if (!names.Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            ProfileClientsBox.Text = string.Join(Environment.NewLine, names.Append(name));
        }
    }

    private static string HdrTag(ProfileValueMode mode, bool on) => mode switch
    {
        ProfileValueMode.Fixed => on ? HdrOnTag : HdrOffTag,
        _ => mode.ToString(),
    };

    private static void SelectTag(ListBox box, string tag) =>
        box.SelectedItem = box.Items.OfType<ListBoxItem>().FirstOrDefault(item => string.Equals(item.Tag as string, tag, StringComparison.Ordinal));

    private static string? TagOf(ListBox box) => (box.SelectedItem as ListBoxItem)?.Tag as string;

    private static ProfileValueMode ModeOf(ListBox box) =>
        Enum.TryParse(TagOf(box), out ProfileValueMode mode) ? mode : ProfileValueMode.Leave;

    private static ProfileValueMode HdrModeOf(ListBox box) =>
        TagOf(box) is HdrOnTag or HdrOffTag ? ProfileValueMode.Fixed : ModeOf(box);
}

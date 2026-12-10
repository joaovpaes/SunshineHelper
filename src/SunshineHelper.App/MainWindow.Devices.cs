using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using SunshineHelper.Domain.Devices;
using SunshineHelper.Domain.Settings;
using Button = System.Windows.Controls.Button;
using Path = System.Windows.Shapes.Path;

namespace SunshineHelper.App;

/// <summary>The Devices screen (docs/adr/0014-registro-de-aparelhos.md): the devices that
/// have connected, as Moonlight names them, one row each as in the prototype. The list itself
/// lives in <c>DeviceRegistry</c> (Application); this file only shows it.</summary>
public partial class MainWindow
{
    /// <summary>The registry builds a new list on every change, so comparing the reference is
    /// enough to know whether the screen is already up to date.</summary>
    private IReadOnlyList<KnownDevice>? _devicesShown;

    private void LoadDevices(bool force)
    {
        var devices = _host.Devices.Devices;
        if (!force && ReferenceEquals(devices, _devicesShown))
        {
            return;
        }

        _devicesShown = devices;
        DevicesList.Children.Clear();
        for (int i = 0; i < devices.Count; i++)
        {
            DevicesList.Children.Add(BuildDeviceRow(devices[i], first: i == 0, last: i == devices.Count - 1));
        }

        DevicesEmptyText.Visibility = devices.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Called by the one-second timer: a device that connects while the screen is
    /// open shows up by itself.</summary>
    private void RefreshDevicesIfVisible()
    {
        if (IsVisible && DevicesCard.Visibility == Visibility.Visible)
        {
            LoadDevices(force: false);
        }
    }

    /// <summary>One row: icon, name over the last connection and the profile badge, which together
    /// open the profile; the actions sit on the right, outside that button.</summary>
    private Border BuildDeviceRow(KnownDevice device, bool first, bool last)
    {
        var settings = _host.Settings.Current;
        var own = ClientProfileSelector.FindByClientName(settings, device.Name);
        var shown = own ?? settings.Profiles.FirstOrDefault(
            profile => string.Equals(profile.Name, device.LastProfileName, StringComparison.OrdinalIgnoreCase));
        string badge = shown?.Name ?? Text("Devices.FollowClient");
        string details = device.Details(LastSeenText(device.LastSeen));

        var icon = new Path { Data = (Geometry)FindResource("Icon.Monitor") };
        icon.SetResourceReference(Shape.FillProperty, "Brush.Info");
        var canvas = new Canvas { Width = (double)FindResource("Size.Icon"), Height = (double)FindResource("Size.Icon") };
        canvas.Children.Add(icon);
        var tile = new Border
        {
            Style = (Style)FindResource("Tile.Row"),
            Child = new Viewbox { Width = (double)FindResource("Size.NavIcon"), Height = (double)FindResource("Size.NavIcon"), Child = canvas },
        };
        DockPanel.SetDock(tile, Dock.Left);

        var badgeText = new TextBlock { Style = (Style)FindResource(shown is null ? "Text.Chip" : "Text.Chip.Accent"), Text = badge };
        var chip = new Border { Style = (Style)FindResource(shown is null ? "Chip" : "Chip.Accent"), Child = badgeText };
        chip.VerticalAlignment = System.Windows.VerticalAlignment.Center;
        chip.SetResourceReference(MarginProperty, "Space.Left.4");
        DockPanel.SetDock(chip, Dock.Right);

        var texts = new StackPanel { VerticalAlignment = System.Windows.VerticalAlignment.Center };
        texts.SetResourceReference(MarginProperty, "Space.Left.4");
        texts.Children.Add(new TextBlock { Style = (Style)FindResource("Text.Strong"), Text = device.Name });
        texts.Children.Add(new TextBlock { Style = (Style)FindResource("Text.Caption"), Text = details });

        var summary = new DockPanel();
        summary.Children.Add(tile);
        summary.Children.Add(chip);
        summary.Children.Add(texts);

        var open = new Button { Style = (Style)FindResource("Button.Row"), Content = summary, HorizontalContentAlignment = System.Windows.HorizontalAlignment.Stretch };
        AutomationProperties.SetName(open, device.Name + ", " + details + ", " + badge);
        open.Click += (_, _) => OpenDeviceProfile(device.Name, shown?.Id);

        var content = new DockPanel();
        var forget = RowButton("Devices.Forget", "Devices.ForgetNamed", device.Name);
        forget.Click += (_, _) => _host.Fire(ForgetDeviceAsync(device.Name), "ui", "OnForgetDevice");
        DockPanel.SetDock(forget, Dock.Right);
        content.Children.Add(forget);

        if (own is null)
        {
            var create = RowButton("Devices.CreateProfile", "Devices.CreateProfileNamed", device.Name);
            create.Click += (_, _) => OpenDeviceProfile(device.Name, profileId: null);
            DockPanel.SetDock(create, Dock.Right);
            content.Children.Add(create);
        }

        content.Children.Add(open);

        var line = new Border { Style = (Style)FindResource("Row"), Child = content };
        if (first)
        {
            line.BorderThickness = default;
        }

        // The card already gives the room above the first row and below the last one.
        var pad = (Thickness)FindResource("Pad.Row");
        line.Padding = new Thickness(0, first ? 0 : pad.Top, 0, last ? 0 : pad.Bottom);
        return line;
    }

    private Button RowButton(string textKey, string nameKey, string device)
    {
        var button = new Button
        {
            Style = (Style)FindResource("Button.Secondary"),
            Content = Text(textKey),
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
        };
        button.SetResourceReference(MarginProperty, "Space.Left.2");
        AutomationProperties.SetName(button, string.Format(CultureInfo.CurrentCulture, Text(nameKey), device));
        return button;
    }

    private string LastSeenText(DateTimeOffset lastSeen)
    {
        var local = lastSeen.ToLocalTime().DateTime;
        switch (LastSeen.AgeOf(local, DateTime.Now))
        {
            case LastSeenAge.Today:
                return string.Format(CultureInfo.CurrentCulture, Text("Devices.SeenToday"), local.ToString("t", CultureInfo.CurrentCulture));
            case LastSeenAge.ThisWeek:
                // The day's name follows the app's language, not the one Windows formats dates in.
                var language = CultureInfo.GetCultureInfo(Text("App.Culture"));
                string day = local.ToString("dddd", language);
                return char.ToUpper(day[0], language) + day[1..];
            default:
                return local.ToString("d", CultureInfo.CurrentCulture);
        }
    }

    /// <summary>Opens the Profiles screen: on the given profile, otherwise on a new profile
    /// already named after the device. Nothing is saved until the user clicks Save profile.</summary>
    private void OpenDeviceProfile(string name, string? profileId)
    {
        foreach (ListBoxItem nav in NavList.Items)
        {
            if (nav.Tag is "Profiles")
            {
                NavList.SelectedItem = nav;
            }
        }

        if (profileId is not null)
        {
            LoadProfiles(profileId);
            ProfilesMessage.Text = string.Empty;
            return;
        }

        // The blank "(new profile)" entry, filled with the device's name.
        LoadProfiles(selectId: null);
        _loadingProfiles = true;
        ProfileList.SelectedIndex = 0;
        _loadingProfiles = false;
        FillProfileForm(null, ProfileForm.NewForDevice(name));
        ProfilesMessage.Text = string.Format(CultureInfo.CurrentCulture, Text("Devices.ProfileDraft"), name);
    }

    private async Task ForgetDeviceAsync(string name)
    {
        await _host.Devices.ForgetAsync(name, CancellationToken.None);
        DevicesMessage.Text = Text("Devices.Forgotten");
        LoadDevices(force: true);
    }
}

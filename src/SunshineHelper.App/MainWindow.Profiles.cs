using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Infrastructure.Fps;

namespace SunshineHelper.App;

/// <summary>The Profiles screen (docs/adr/0009-tela-de-perfis.md). The rules live in
/// <see cref="ProfileForm"/>; this file only moves text between the fields and it.</summary>
public partial class MainWindow
{
    /// <summary>Id of the profile on screen; null while a new one is being written.</summary>
    private string? _editingProfileId;

    private bool _loadingProfiles;

    /// <summary>The profile as it was when the form was filled, and what the form held then: to tell
    /// whether the profile changed elsewhere and whether the form has edits not saved yet.</summary>
    private ClientProfile? _shownProfile;

    private ProfileFormInput? _shownInput;

    private void LoadProfiles(string? selectId)
    {
        _loadingProfiles = true;
        var settings = _host.Settings.Current;

        ProfileList.Items.Clear();
        ProfileList.Items.Add(new ListBoxItem { Tag = null, Content = Text("Profiles.NewItem") });
        foreach (var profile in settings.Profiles)
        {
            ProfileList.Items.Add(new ListBoxItem { Tag = profile.Id, Content = profile.Name });
        }

        // Opens on the first real profile; with none yet, on the blank "new" entry.
        string? target = selectId ?? (settings.Profiles.Count > 0 ? settings.Profiles[0].Id : null);
        ProfileList.SelectedIndex = 0;
        foreach (ListBoxItem item in ProfileList.Items)
        {
            if (item.Tag is string id && string.Equals(id, target, StringComparison.Ordinal))
            {
                ProfileList.SelectedItem = item;
            }
        }

        _loadingProfiles = false;
        FillProfileForm(FindProfile(settings, (ProfileList.SelectedItem as ListBoxItem)?.Tag as string));
    }

    private static ClientProfile? FindProfile(AppSettings settings, string? id) =>
        id is null ? null : settings.Profiles.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.Ordinal));

    /// <param name="preset">Starting text for a new profile (the Devices screen passes the
    /// device's name); ignored when an existing profile is shown.</param>
    private void FillProfileForm(ClientProfile? profile, ProfileFormInput? preset = null)
    {
        CancelProfileRecording();
        _loadingProfiles = true;
        _editingProfileId = profile?.Id;

        var input = profile is null ? preset ?? new ProfileFormInput() : ProfileForm.FromProfile(profile);
        ProfileNameBox.Text = input.Name;
        ProfileClientsBox.Text = input.ClientNamesText;
        SelectMode(ResolutionModeBox, input.ResolutionMode);
        ResolutionBox.Text = input.ResolutionText;
        SelectMode(HdrModeBox, input.HdrMode);
        HdrOnBox.IsChecked = input.HdrOn;
        SelectMode(FpsModeBox, input.FpsMode);
        FpsBox.Text = input.FpsText;
        RevertOnDisconnectBox.IsChecked = input.RevertOnDisconnect;
        ProfileDelayBox.Text = input.LauncherDelayText;
        DefaultProfileBox.IsChecked = profile is not null
            && string.Equals(_host.Settings.Current.DefaultProfileId, profile.Id, StringComparison.Ordinal);

        DeleteProfileButton.IsEnabled = profile is not null;
        ProfilesMessage.Text = string.Empty;
        _loadingProfiles = false;
        UpdateModeFields();
        ShowProfileCombos();

        _shownProfile = profile;
        _shownInput = ReadProfileForm();
    }

    /// <summary>The settings were saved from somewhere else (the overlay's "Save to profile",
    /// docs/adr/0023-salvar-no-perfil-pelo-overlay.md). If the profile on screen changed, the form
    /// shows it now, so a later save does not put old values over it; with edits not saved yet it only
    /// warns and leaves them alone.</summary>
    private void OnSettingsPublished(AppSettings settings)
    {
        if (_editingProfileId is not { } id || Equals(FindProfile(settings, id), _shownProfile))
        {
            return;
        }

        if (!Equals(ReadProfileForm(), _shownInput))
        {
            ProfilesMessage.Text = Text("Profiles.ChangedElsewhereDirty");
            return;
        }

        LoadProfiles(FindProfile(settings, id) is null ? null : id);
        ProfilesMessage.Text = Text("Profiles.ChangedElsewhere");
    }

    private ProfileFormInput ReadProfileForm() => new()
    {
        Name = ProfileNameBox.Text,
        ClientNamesText = ProfileClientsBox.Text,
        ResolutionMode = ModeOf(ResolutionModeBox),
        ResolutionText = ResolutionBox.Text,
        HdrMode = ModeOf(HdrModeBox),
        HdrOn = HdrOnBox.IsChecked == true,
        FpsMode = ModeOf(FpsModeBox),
        FpsText = FpsBox.Text,
        RevertOnDisconnect = RevertOnDisconnectBox.IsChecked == true,
        LauncherDelayText = ProfileDelayBox.Text,
    };

    private void OnProfileSelected(object sender, SelectionChangedEventArgs e)
    {
        if (_loadingProfiles || ProfileList.SelectedItem is not ListBoxItem item)
        {
            return;
        }

        FillProfileForm(FindProfile(_host.Settings.Current, item.Tag as string));
    }

    private void OnNewProfile(object sender, RoutedEventArgs e) => ProfileList.SelectedIndex = 0;

    private void OnProfileModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_loadingProfiles)
        {
            UpdateModeFields();
        }
    }

    /// <summary>The value boxes only matter in "Fixed value" mode.</summary>
    private void UpdateModeFields()
    {
        ResolutionBox.IsEnabled = ModeOf(ResolutionModeBox) == ProfileValueMode.Fixed;
        HdrOnBox.IsEnabled = ModeOf(HdrModeBox) == ProfileValueMode.Fixed;
        FpsBox.IsEnabled = ModeOf(FpsModeBox) == ProfileValueMode.Fixed;
        UpdateFpsPermissionNotice();
    }

    /// <summary>Shown only when the profile touches FPS and RTSS is there but not writable.</summary>
    private void UpdateFpsPermissionNotice()
    {
        bool usesFps = ModeOf(FpsModeBox) != ProfileValueMode.Leave;
        FpsPermissionPanel.Visibility = usesFps && RtssProfileAccess.Check() == RtssProfileAccessStatus.Missing
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void OnRepairRtss(object sender, RoutedEventArgs e) => _host.Fire(OnRepairRtssAsync(sender, e), "ui", "OnRepairRtss");


    private async Task OnRepairRtssAsync(object sender, RoutedEventArgs e)
    {
        RepairButton.IsEnabled = false;
        ProfilesMessage.Text = Text("Profiles.Fps.Repairing");
        try
        {
            // Blocks until the UAC prompt is answered (up to 60 s): never on the UI thread.
            var result = await Task.Run(RtssProfileAccess.RequestGrant);
            ProfilesMessage.Text = result.Outcome == RtssGrantOutcome.Granted
                ? Text("Profiles.Fps.Repaired")
                : string.Format(CultureInfo.CurrentCulture, Text("Profiles.Fps.RepairFailed"), result.Message);
        }
        finally
        {
            RepairButton.IsEnabled = true;
            UpdateFpsPermissionNotice();
        }
    }

    private void OnSaveProfile(object sender, RoutedEventArgs e) => _host.Fire(OnSaveProfileAsync(sender, e), "ui", "OnSaveProfile");


    private async Task OnSaveProfileAsync(object sender, RoutedEventArgs e)
    {
        var current = _host.Settings.Current;
        var existing = FindProfile(current, _editingProfileId);
        var otherIds = current.Profiles.Select(p => p.Id).ToList();

        var result = ProfileForm.Build(ReadProfileForm(), existing, otherIds);
        if (result.Profile is not { } profile)
        {
            ProfilesMessage.Text = string.Join(' ', result.Errors.Select(error => Text(error switch
            {
                ProfileFormError.NameEmpty => "Profiles.Error.Name",
                ProfileFormError.ResolutionInvalid => "Profiles.Error.Resolution",
                ProfileFormError.FpsInvalid => "Profiles.Error.Fps",
                _ => "Profiles.Error.Delay",
            })));
            return;
        }

        bool makeDefault = DefaultProfileBox.IsChecked == true;
        if (await TrySaveProfilesAsync(settings => WithProfile(settings, profile, makeDefault)))
        {
            LoadProfiles(profile.Id);
            ProfilesMessage.Text = Text("Profiles.Saved");
        }
    }

    private static AppSettings WithProfile(AppSettings settings, ClientProfile profile, bool makeDefault)
    {
        var profiles = settings.Profiles.ToList();
        int index = profiles.FindIndex(p => string.Equals(p.Id, profile.Id, StringComparison.Ordinal));
        if (index >= 0)
        {
            profiles[index] = profile;
        }
        else
        {
            profiles.Add(profile);
        }

        bool wasDefault = string.Equals(settings.DefaultProfileId, profile.Id, StringComparison.Ordinal);
        string? defaultId = makeDefault ? profile.Id : wasDefault ? null : settings.DefaultProfileId;
        return settings with { Profiles = profiles, DefaultProfileId = defaultId };
    }

    private void OnDeleteProfile(object sender, RoutedEventArgs e) => _host.Fire(OnDeleteProfileAsync(sender, e), "ui", "OnDeleteProfile");


    private async Task OnDeleteProfileAsync(object sender, RoutedEventArgs e)
    {
        var profile = FindProfile(_host.Settings.Current, _editingProfileId);
        if (profile is null)
        {
            return;
        }

        var answer = System.Windows.MessageBox.Show(
            this,
            string.Format(CultureInfo.CurrentCulture, Text("Profiles.DeleteConfirm"), profile.Name),
            Text("Profiles.DeleteTitle"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);
        if (answer != MessageBoxResult.Yes)
        {
            return;
        }

        string id = profile.Id;
        if (await TrySaveProfilesAsync(settings => settings with
        {
            Profiles = settings.Profiles.Where(p => !string.Equals(p.Id, id, StringComparison.Ordinal)).ToList(),
            DefaultProfileId = string.Equals(settings.DefaultProfileId, id, StringComparison.Ordinal)
                ? null
                : settings.DefaultProfileId,
        }))
        {
            LoadProfiles(selectId: null);
            ProfilesMessage.Text = Text("Profiles.Deleted");
        }
    }

    /// <summary>Same as <see cref="TrySaveAsync"/>, but the error goes to this screen's message line.</summary>
    private async Task<bool> TrySaveProfilesAsync(Func<AppSettings, AppSettings> change)
    {
        bool saved = await TrySaveAsync(change);
        if (!saved)
        {
            ProfilesMessage.Text = GeneralMessage.Text;
            GeneralMessage.Text = string.Empty;
        }

        return saved;
    }

    private static void SelectMode(System.Windows.Controls.ComboBox box, ProfileValueMode mode)
    {
        string tag = mode.ToString();
        foreach (ComboBoxItem item in box.Items)
        {
            if (string.Equals(item.Tag as string, tag, StringComparison.Ordinal))
            {
                box.SelectedItem = item;
                return;
            }
        }
    }

    private static ProfileValueMode ModeOf(System.Windows.Controls.ComboBox box) =>
        box.SelectedItem is ComboBoxItem { Tag: string tag } && Enum.TryParse(tag, out ProfileValueMode mode)
            ? mode
            : ProfileValueMode.Leave;
}

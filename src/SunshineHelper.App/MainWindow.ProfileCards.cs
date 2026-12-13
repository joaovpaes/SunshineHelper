using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using SunshineHelper.Domain.Settings;
using Path = System.Windows.Shapes.Path;

namespace SunshineHelper.App;

/// <summary>The overview of the Profiles screen as in the prototype: a card per profile and the
/// summary of the chosen one. The form (the editor) is in MainWindow.Profiles.cs.</summary>
public partial class MainWindow
{
    private bool IsEditingProfile => ProfileEditor.Visibility == Visibility.Visible;

    /// <summary>Shows the overview or the editor; the header button only makes sense in the overview.</summary>
    private void ShowProfilesView(bool editing)
    {
        ProfilesOverview.Visibility = editing ? Visibility.Collapsed : Visibility.Visible;
        ProfileEditor.Visibility = editing ? Visibility.Visible : Visibility.Collapsed;

        // The editor has its own header (title, Cancel and Save), as in the prototype.
        PageHeader.Visibility = editing ? Visibility.Collapsed : Visibility.Visible;
        if (editing)
        {
            ProfileTabs.SelectedIndex = 0;
        }

        NewProfileButton.Visibility = !editing && ProfilesCard.Visibility == Visibility.Visible
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private ListBoxItem BuildProfileCard(ClientProfile profile)
    {
        bool isDefault = string.Equals(_host.Settings.Current.DefaultProfileId, profile.Id, StringComparison.Ordinal);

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

        var texts = new StackPanel { VerticalAlignment = System.Windows.VerticalAlignment.Center };
        texts.SetResourceReference(MarginProperty, "Space.Left.3");
        texts.Children.Add(new TextBlock { Style = (Style)FindResource("Text.Strong"), Text = profile.Name, TextTrimming = TextTrimming.CharacterEllipsis });
        var subtitle = new TextBlock { Style = (Style)FindResource("Text.Caption"), TextTrimming = TextTrimming.CharacterEllipsis };
        subtitle.Inlines.Add(new Run(FirstClientName(profile)));
        if (isDefault)
        {
            var mark = new Run(" · " + Text("Profiles.Summary.Default"));
            mark.SetResourceReference(TextElement.ForegroundProperty, "Brush.AccentText");
            subtitle.Inlines.Add(mark);
        }

        texts.Children.Add(subtitle);

        var head = new DockPanel();
        head.Children.Add(tile);
        head.Children.Add(texts);

        var chips = new WrapPanel();
        chips.SetResourceReference(MarginProperty, "Space.Top.4");
        foreach (string chip in ChipsOf(profile))
        {
            var chipBox = new Border
            {
                Style = (Style)FindResource("Chip"),
                Child = new TextBlock { Style = (Style)FindResource("Text.Chip"), Text = chip },
            };
            chipBox.SetResourceReference(MarginProperty, "Space.Chip.Wrap");
            chips.Children.Add(chipBox);
        }

        var body = new StackPanel();
        body.Children.Add(head);
        body.Children.Add(chips);

        var item = new ListBoxItem { Tag = profile.Id, Content = body };
        AutomationProperties.SetName(item, profile.Name);
        return item;
    }

    private string FirstClientName(ClientProfile profile) =>
        profile.Match.ClientNames.Count > 0 ? profile.Match.ClientNames[0] : Text("Profiles.Summary.NoDevice");

    /// <summary>The short chips of a card: one per value the profile actually sets.</summary>
    private List<string> ChipsOf(ClientProfile profile)
    {
        var chips = new List<string>();
        var display = profile.Display;
        AddChip(chips, display.Resolution, r => $"{r.Width}×{r.Height}", "Profiles.Chip.Resolution.Follow");
        AddChip(chips, display.Hdr, on => on ? "HDR" : "SDR", "Profiles.Chip.Hdr.Follow");
        AddChip(chips, display.FpsLimit, fps => $"{fps} FPS", "Profiles.Chip.Fps.Follow");
        return chips;
    }

    private void AddChip<T>(List<string> chips, ProfileValue<T> value, Func<T, string> format, string followKey)
    {
        switch (value.Mode)
        {
            case ProfileValueMode.Fixed when value.FixedValue is { } fixedValue:
                chips.Add(format(fixedValue));
                break;
            case ProfileValueMode.FollowClient:
                chips.Add(Text(followKey));
                break;
        }
    }

    private void FillProfileCards(IReadOnlyList<ClientProfile> profiles)
    {
        ProfileList.Items.Clear();
        foreach (var profile in profiles)
        {
            ProfileList.Items.Add(BuildProfileCard(profile));
        }

        ProfilesEmpty.Visibility = profiles.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void FillProfileSummary(ClientProfile? profile)
    {
        ProfileSummaryCard.Visibility = profile is null ? Visibility.Collapsed : Visibility.Visible;
        if (profile is null)
        {
            return;
        }

        var settings = _host.Settings.Current;
        bool isDefault = string.Equals(settings.DefaultProfileId, profile.Id, StringComparison.Ordinal);
        SummaryName.Text = profile.Name;
        SummaryWhen.Text = profile.Match.ClientNames.Count > 0
            ? string.Format(CultureInfo.CurrentCulture, Text("Profiles.Summary.When"), string.Join(", ", profile.Match.ClientNames))
            : Text(isDefault ? "Profiles.Summary.WhenDefault" : "Profiles.Summary.NoDevice");

        SummaryResolution.Text = ValueText(profile.Display.Resolution, r => $"{r.Width} × {r.Height}");
        SummaryHdr.Text = ValueText(profile.Display.Hdr, on => Text(on ? "Panel.Value.On" : "Panel.Value.Off"));
        SummaryFps.Text = ValueText(profile.Display.FpsLimit, fps => $"{fps} FPS");
        SummaryDisconnect.Text = Text(profile.RevertOnDisconnect ? "Profiles.Summary.Revert" : "Profiles.Summary.Wait");

        var combo = ComboEdits.InEffect(settings, ControllerSettings.OverlayComboId, profile.Id);
        SummaryOverlay.Text = string.Format(
            CultureInfo.CurrentCulture,
            Text("Profiles.Summary.OverlayValue"),
            DescribeButtons(combo.ToMask()),
            HoldSeconds(combo.HoldMs));
    }

    private string ValueText<T>(ProfileValue<T> value, Func<T, string> format) => value.Mode switch
    {
        ProfileValueMode.Fixed when value.FixedValue is { } fixedValue => format(fixedValue),
        ProfileValueMode.FollowClient => Text("Profiles.Mode.Follow"),
        _ => Text("Profiles.Mode.Leave"),
    };

    private void OnEditProfile(object sender, RoutedEventArgs e)
    {
        if (_editingProfileId is not null)
        {
            ShowProfilesView(editing: true);
        }
    }

    private void OnDuplicateProfile(object sender, RoutedEventArgs e) => _host.Fire(OnDuplicateProfileAsync(), "ui", "OnDuplicateProfile");

    private async Task OnDuplicateProfileAsync()
    {
        var profile = FindProfile(_host.Settings.Current, _editingProfileId);
        if (profile is null || !await MayLeaveEditorAsync())
        {
            return;
        }

        // A copy is a new, unsaved profile: it has no device names yet (a name can belong to one profile only).
        var copy = ProfileForm.FromProfile(profile) with
        {
            Name = string.Format(CultureInfo.CurrentCulture, Text("Profiles.Copy"), profile.Name),
            ClientNamesText = string.Empty,
        };
        StartNewProfile(copy);
    }

    private void OnProfilesBack(object sender, RoutedEventArgs e) => _host.Fire(OnProfilesBackAsync(), "ui", "OnProfilesBack");

    private async Task OnProfilesBackAsync()
    {
        if (!await MayLeaveEditorAsync())
        {
            return;
        }

        LoadProfiles(_editingProfileId);
        ShowProfilesView(editing: false);
    }

    /// <summary>The editor, blank (or filled with <paramref name="preset"/>), for a profile that does not exist yet.</summary>
    private void StartNewProfile(ProfileFormInput? preset)
    {
        _loadingProfiles = true;
        ProfileList.SelectedItem = null;
        _loadingProfiles = false;
        FillProfileForm(null, preset);
        FillProfileSummary(null);
        ShowProfilesView(editing: true);
    }
}

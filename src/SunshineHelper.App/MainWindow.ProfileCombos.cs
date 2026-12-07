using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.App;

/// <summary>
/// The "Controle" part of the Profiles screen (docs/adr/0020-combos-por-perfil-e-gravacao-pelo-overlay.md,
/// section 6): for each combo, whether the profile uses the global one or has its own, with record,
/// hold time and "use the global". The rules live in <see cref="ComboRecording"/> and
/// <see cref="ComboEdits"/> (tested); this file only draws and reads the controller while recording.
/// </summary>
public partial class MainWindow
{
    private static readonly string[] _profileComboIds = [ControllerSettings.CloseGameComboId, ControllerSettings.OverlayComboId];

    private readonly DispatcherTimer _profileRecordTimer = new() { Interval = TimeSpan.FromMilliseconds(50) };
    private readonly List<ProfileComboRow> _profileComboRows = [];
    private readonly StackPanel _profileCombosBody = new();
    private readonly TextBlock _profileCombosNote = new();
    private ComboRecording? _profileRecording;
    private ProfileComboRow? _profileRecordingRow;

    /// <summary>The controls of one combo on the Profiles screen.</summary>
    private sealed class ProfileComboRow
    {
        public ProfileComboRow(string comboId)
        {
            ComboId = comboId;
        }

        public string ComboId { get; }

        public TextBlock State { get; } = new();

        public TextBlock Message { get; } = new();

        public System.Windows.Controls.Button Record { get; } = new();

        public System.Windows.Controls.Button UseGlobal { get; } = new();

        public System.Windows.Controls.Button Less { get; } = new();

        public System.Windows.Controls.Button More { get; } = new();
    }

    private void BuildProfileCombos()
    {
        var title = new TextBlock { Style = (Style)FindResource("Text.Label") };
        title.SetResourceReference(TextBlock.TextProperty, "Profiles.Combos.Title");
        var hint = new TextBlock { Margin = new Thickness(0, 8, 0, 0), Style = (Style)FindResource("Text.Dim"), TextWrapping = TextWrapping.Wrap };
        hint.SetResourceReference(TextBlock.TextProperty, "Profiles.Combos.Hint");

        _profileCombosNote.Margin = new Thickness(0, 8, 0, 0);
        _profileCombosNote.Style = (Style)FindResource("Text.Dim");
        _profileCombosNote.TextWrapping = TextWrapping.Wrap;
        _profileCombosNote.SetResourceReference(TextBlock.TextProperty, "Profiles.Combos.SaveFirst");

        ProfileCombosHost.Children.Add(title);
        ProfileCombosHost.Children.Add(hint);
        ProfileCombosHost.Children.Add(_profileCombosNote);
        ProfileCombosHost.Children.Add(_profileCombosBody);

        foreach (string comboId in _profileComboIds)
        {
            var row = new ProfileComboRow(comboId);
            var name = new TextBlock { Margin = new Thickness(0, 16, 0, 0), Style = (Style)FindResource("Text.Body"), FontWeight = FontWeights.SemiBold };
            name.SetResourceReference(TextBlock.TextProperty, "Overlay.Control.Combo." + comboId);

            row.State.Margin = new Thickness(0, 4, 0, 0);
            row.State.Style = (Style)FindResource("Text.Body");
            row.State.TextWrapping = TextWrapping.Wrap;

            row.Record.Padding = new Thickness(16, 6, 16, 6);
            row.Record.Style = (Style)FindResource("Button.Primary");
            row.Record.Click += (_, _) => OnProfileComboRecord(row);

            row.UseGlobal.Margin = new Thickness(8, 0, 0, 0);
            row.UseGlobal.Padding = new Thickness(16, 6, 16, 6);
            row.UseGlobal.Style = (Style)FindResource("Button.Secondary");
            row.UseGlobal.SetResourceReference(ContentControl.ContentProperty, "Profiles.Combos.UseGlobal");
            row.UseGlobal.Click += async (_, _) => await OnProfileComboUseGlobalAsync(row);

            row.Less.Margin = new Thickness(16, 0, 0, 0);
            row.Less.Padding = new Thickness(12, 6, 12, 6);
            row.Less.Style = (Style)FindResource("Button.Secondary");
            row.Less.SetResourceReference(ContentControl.ContentProperty, "Controller.Hold.Less");
            row.Less.Click += async (_, _) => await OnProfileComboHoldAsync(row, -HoldStepMs);

            row.More.Margin = new Thickness(8, 0, 0, 0);
            row.More.Padding = new Thickness(12, 6, 12, 6);
            row.More.Style = (Style)FindResource("Button.Secondary");
            row.More.SetResourceReference(ContentControl.ContentProperty, "Controller.Hold.More");
            row.More.Click += async (_, _) => await OnProfileComboHoldAsync(row, HoldStepMs);

            var buttons = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
            buttons.Children.Add(row.Record);
            buttons.Children.Add(row.UseGlobal);
            buttons.Children.Add(row.Less);
            buttons.Children.Add(row.More);

            row.Message.Margin = new Thickness(0, 6, 0, 0);
            row.Message.Style = (Style)FindResource("Text.Dim");
            row.Message.TextWrapping = TextWrapping.Wrap;

            _profileCombosBody.Children.Add(name);
            _profileCombosBody.Children.Add(row.State);
            _profileCombosBody.Children.Add(buttons);
            _profileCombosBody.Children.Add(row.Message);
            _profileComboRows.Add(row);
        }
    }

    /// <summary>Puts the combos of the profile on screen from the saved settings.</summary>
    private void ShowProfileCombos()
    {
        var settings = _host.Settings.Current;
        var profile = FindProfile(settings, _editingProfileId);
        _profileCombosNote.Visibility = profile is null ? Visibility.Visible : Visibility.Collapsed;
        _profileCombosBody.Visibility = profile is null ? Visibility.Collapsed : Visibility.Visible;
        if (profile is null)
        {
            return;
        }

        foreach (var row in _profileComboRows)
        {
            var combo = ComboEdits.InEffect(settings, row.ComboId, profile.Id);
            bool own = ComboEdits.HasOwn(settings, row.ComboId, profile.Id);
            row.State.Text = string.Format(
                CultureInfo.CurrentCulture,
                Text(own ? "Profiles.Combos.Own" : "Profiles.Combos.UsesGlobal"),
                DescribeButtons(combo.ToMask()),
                HoldSeconds(combo.HoldMs));
            row.UseGlobal.IsEnabled = own;
            row.Less.IsEnabled = own;
            row.More.IsEnabled = own;
            row.Record.SetResourceReference(
                ContentControl.ContentProperty,
                ReferenceEquals(row, _profileRecordingRow) ? "Controller.Record.Cancel" : "Profiles.Combos.Record");
        }
    }

    /// <summary>Stops a recording in progress without saving; the caller redraws the rows.</summary>
    private void CancelProfileRecording()
    {
        _profileRecordTimer.Stop();
        _profileRecording = null;
        _profileRecordingRow = null;
    }

    private void OnProfileComboRecord(ProfileComboRow row)
    {
        if (_profileRecording is not null)
        {
            CancelProfileRecording();
            row.Message.Text = string.Empty;
            ShowProfileCombos();
            return;
        }

        if (_editingProfileId is not { } profileId)
        {
            return;
        }

        _controllerPoller ??= new GamepadPoller(_host.GamepadReader);
        _controllerPoller.Read(_controllerClock.Elapsed);
        if (!_controllerPoller.AnyConnected)
        {
            row.Message.Text = Text("Controller.Record.NoController");
            return;
        }

        _profileRecording = new ComboRecording(_host.Settings.Current, row.ComboId, profileId);
        _profileRecordingRow = row;
        row.Message.Text = Text("Overlay.Control.Record.Releasing");
        ShowProfileCombos();
        _profileRecordTimer.Start();
    }

    /// <summary>One look at the controllers every 50 ms while a combo is being recorded here.</summary>
    private void OnProfileRecordTick() => _host.Fire(OnProfileRecordTickAsync(), "ui", "OnProfileRecordTick");

    private async Task OnProfileRecordTickAsync()
    {
        if (_profileRecording is not { } recording || _profileRecordingRow is not { } row || _controllerPoller is null)
        {
            _profileRecordTimer.Stop();
            return;
        }

        var held = _controllerPoller.Read(_controllerClock.Elapsed);
        recording.Feed(new GamepadSample(_controllerPoller.AnyConnected, held));
        if (recording.Stage == ComboRecordingStage.Proposed)
        {
            // Here a person is at the PC with the controller in hand: a good combo is kept without
            // another question. The overlay combo still has to be held once, as everywhere.
            recording.Save();
        }

        switch (recording.Stage)
        {
            case ComboRecordingStage.Releasing:
                row.Message.Text = Text("Overlay.Control.Record.Releasing");
                return;
            case ComboRecordingStage.Waiting:
                row.Message.Text = Text("Overlay.Control.Record.Waiting");
                return;
            case ComboRecordingStage.Pressing:
                row.Message.Text = Text("Overlay.Control.Record.Pressing") + " " + DescribeButtons(recording.Recorded);
                return;
            case ComboRecordingStage.Confirming:
                row.Message.Text = Text("Overlay.Control.Record.Confirming") + " (" + recording.ConfirmProgress.ToString("P0", CultureInfo.CurrentCulture) + ")";
                return;
            case ComboRecordingStage.Rejected:
                CancelProfileRecording();
                ShowProfileCombos();
                row.Message.Text = DescribeIssues(recording.Issues);
                return;
            case ComboRecordingStage.Cancelled:
                CancelProfileRecording();
                ShowProfileCombos();
                string notice = recording.CancelReason switch
                {
                    ComboRecordingCancelReason.TimedOut => "TimedOut",
                    ComboRecordingCancelReason.Disconnected => "Disconnected",
                    ComboRecordingCancelReason.NotConfirmed => "NotConfirmed",
                    _ => "Cancelled",
                };
                row.Message.Text = Text("Overlay.Control.Notice." + notice);
                return;
            case ComboRecordingStage.Saved:
                CancelProfileRecording();
                var combo = new ComboSettings { Buttons = ComboCheck.Split(recording.Recorded), HoldMs = recording.HoldMs };
                string comboId = recording.ComboId;
                string? profileId = recording.ProfileId;
                bool saved = await TrySaveProfilesAsync(settings => ComboEdits.WithCombo(settings, comboId, combo, profileId));
                ShowProfileCombos();
                row.Message.Text = saved ? Text("Profiles.Combos.Saved") : string.Empty;
                return;
            default:
                return;
        }
    }

    private async Task OnProfileComboUseGlobalAsync(ProfileComboRow row)
    {
        if (_editingProfileId is not { } profileId)
        {
            return;
        }

        CancelProfileRecording();
        string comboId = row.ComboId;
        bool saved = await TrySaveProfilesAsync(settings => ComboEdits.HasOwn(settings, comboId, profileId) ? ComboEdits.UseGlobal(settings, comboId, profileId) : settings);
        ShowProfileCombos();
        row.Message.Text = saved ? Text("Profiles.Combos.Saved") : string.Empty;
    }

    private async Task OnProfileComboHoldAsync(ProfileComboRow row, int deltaMs)
    {
        if (_editingProfileId is not { } profileId)
        {
            return;
        }

        CancelProfileRecording();
        string comboId = row.ComboId;

        // Only a combo of the profile's own is changed here; changing the one it borrows from the
        // global settings would change every other profile too.
        _ = await TrySaveProfilesAsync(settings => ComboEdits.HasOwn(settings, comboId, profileId) ? ComboEdits.ChangeHold(settings, comboId, profileId, deltaMs) : settings);
        ShowProfileCombos();
    }

    /// <summary>On the Controller screen: which profiles have a combo of their own, since that
    /// screen only edits the global ones.</summary>
    private void ShowControllerProfilesNotice()
    {
        var names = new List<string>();
        foreach (var profile in _host.Settings.Current.Profiles)
        {
            if (profile.Controller is { } own && (own.OverlayCombo is not null || own.CloseGameCombo is not null))
            {
                names.Add(profile.Name);
            }
        }

        ControllerProfilesNotice.Visibility = names.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        ControllerProfilesNotice.Text = names.Count > 0
            ? string.Format(CultureInfo.CurrentCulture, Text("Controller.ProfilesNotice"), string.Join(", ", names))
            : string.Empty;
    }
}

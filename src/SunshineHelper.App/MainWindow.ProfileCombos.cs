using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.App;

/// <summary>
/// The "Controle" part of the Profiles screen (docs/adr/0020-combos-por-perfil-e-gravacao-pelo-overlay.md,
/// section 6 and addendum E18): for each combo, whether the profile uses the global one or has its own,
/// with record and "use the global" ("Usar o padrão" on screen). Like the other tabs, nothing is saved
/// before "Save". The rules live in <see cref="ProfileComboDraft"/>, <see cref="ComboRecording"/> and
/// <see cref="ComboEdits"/> (tested); this file only draws and reads the controller while recording.
/// </summary>
public partial class MainWindow
{
    private static readonly string[] _profileComboIds = [ControllerSettings.OverlayComboId, ControllerSettings.CloseGameComboId];

    private readonly DispatcherTimer _profileRecordTimer = new() { Interval = TimeSpan.FromMilliseconds(50) };
    private readonly List<ProfileComboRow> _profileComboRows = [];

    /// <summary>The combos on the form, saved or not; null when the profile uses the global ones.</summary>
    private ProfileControllerSettings? _profileCombos;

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

        public StackPanel Glyphs { get; } = new() { Orientation = System.Windows.Controls.Orientation.Horizontal };

        public TextBlock Note { get; } = new() { VerticalAlignment = System.Windows.VerticalAlignment.Center };

        public TextBlock Message { get; } = new();

        public System.Windows.Controls.Button Record { get; } = new();

        public System.Windows.Controls.Button UseGlobal { get; } = new();
    }

    private void BuildProfileCombos()
    {
        foreach (string comboId in _profileComboIds)
        {
            var row = new ProfileComboRow(comboId);
            ProfileCombosHost.Children.Add(BuildProfileComboRow(row));
            _profileComboRows.Add(row);
        }
    }

    /// <summary>A field like the ones of the other tabs (protótipo, tela 14): the name on the left; on the right
    /// the buttons with the hold time, then the two actions and what the recording has to say.</summary>
    private Grid BuildProfileComboRow(ProfileComboRow row)
    {
        AutomationProperties.SetAutomationId(row.Note, "ProfileComboNote." + row.ComboId);
        row.Note.SetResourceReference(MarginProperty, "Space.Left.4");
        row.Note.SetResourceReference(StyleProperty, "Text.Caption");
        var combo = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
        combo.Children.Add(row.Glyphs);
        combo.Children.Add(row.Note);

        AutomationProperties.SetAutomationId(row.Record, "ProfileComboRecord." + row.ComboId);
        row.Record.SetResourceReference(MarginProperty, "Space.Buttons");
        row.Record.SetResourceReference(StyleProperty, "Button.Secondary");
        row.Record.Click += (_, _) => OnProfileComboRecord(row);

        AutomationProperties.SetAutomationId(row.UseGlobal, "ProfileComboUseGlobal." + row.ComboId);
        row.UseGlobal.SetResourceReference(MarginProperty, "Space.Buttons");
        row.UseGlobal.SetResourceReference(StyleProperty, "Button.Link");
        row.UseGlobal.SetResourceReference(PaddingProperty, "Space.Button");
        row.UseGlobal.SetResourceReference(ContentControl.ContentProperty, "Profiles.Combos.UseGlobal");
        row.UseGlobal.Click += (_, _) => OnProfileComboUseGlobal(row);

        var buttons = new WrapPanel();
        buttons.Children.Add(row.Record);
        buttons.Children.Add(row.UseGlobal);

        row.Message.SetResourceReference(MarginProperty, "Space.Top.2");
        row.Message.SetResourceReference(StyleProperty, "Text.Message");

        var value = new StackPanel();
        value.Children.Add(combo);
        value.Children.Add(buttons);
        value.Children.Add(row.Message);
        Grid.SetColumn(value, 1);

        var label = new ColumnDefinition();
        label.SetResourceReference(ColumnDefinition.WidthProperty, "Size.FieldLabel");
        var field = new Grid();
        field.SetResourceReference(MarginProperty, "Space.Top.4");
        field.ColumnDefinitions.Add(label);
        field.ColumnDefinitions.Add(new ColumnDefinition());
        field.Children.Add(Line("Overlay.Control.Combo." + row.ComboId, "Text.Label", "Space.Top.2"));
        field.Children.Add(value);
        return field;
    }

    /// <summary>The settings as they would be with the combos on the form.</summary>
    private ProfileComboDraft ComboDraft() => ProfileComboDraft.Of(_host.Settings.Current, _editingProfileId, _profileCombos);

    /// <summary>The form was filled with a profile: its combos, with no message left from the one before.</summary>
    private void FillProfileCombos(ProfileControllerSettings? combos)
    {
        _profileCombos = combos;
        foreach (var row in _profileComboRows)
        {
            row.Message.Text = string.Empty;
        }

        ShowProfileCombos();
    }

    /// <summary>A change on this tab: it goes to the form and waits for "Save" like the other fields.</summary>
    private void PutProfileCombos(ProfileControllerSettings? combos)
    {
        _profileCombos = combos;
        ShowProfileCombos();
        UpdateEditorState();
    }

    /// <summary>Puts the combos of the form on screen.</summary>
    private void ShowProfileCombos()
    {
        var draft = ComboDraft();
        foreach (var row in _profileComboRows)
        {
            var combo = ComboEdits.InEffect(draft.Settings, row.ComboId, draft.ProfileId);
            bool own = ComboEdits.HasOwn(draft.Settings, row.ComboId, draft.ProfileId);
            ControllerGlyphs.Show(row.Glyphs, ComboCheck.Split(combo.ToMask()), button => Text("Button." + button), compact: true);
            row.Note.Text = string.Format(
                CultureInfo.CurrentCulture,
                Text(own ? "Profiles.Combos.Hold" : "Profiles.Combos.HoldDefault"),
                (combo.HoldMs / 1000.0).ToString("0.#", CultureInfo.CurrentCulture));

            // The glyphs are drawings: a screen reader says the buttons with the time.
            AutomationProperties.SetName(row.Note, DescribeButtons(combo.ToMask()) + " · " + row.Note.Text);
            row.UseGlobal.IsEnabled = own;
            row.Record.SetResourceReference(
                ContentControl.ContentProperty,
                ReferenceEquals(row, _profileRecordingRow) ? "Controller.Record.Cancel" : "Profiles.Combos.Record");
        }
    }

    /// <summary>Stops a recording in progress and leaves the form as it was; the caller redraws the rows.</summary>
    private void CancelProfileRecording()
    {
        _profileRecordTimer.Stop();
        if (_profileRecordingRow is { } row)
        {
            row.Message.Text = string.Empty;
        }

        _profileRecording = null;
        _profileRecordingRow = null;
    }

    private void OnProfileComboRecord(ProfileComboRow row)
    {
        if (_profileRecording is not null)
        {
            CancelProfileRecording();
            ShowProfileCombos();
            return;
        }

        _controllerPoller ??= new GamepadPoller(_host.GamepadReader);
        _controllerPoller.Read(_controllerClock.Elapsed);
        if (!_controllerPoller.AnyConnected)
        {
            row.Message.Text = Text("Controller.Record.NoController");
            return;
        }

        var draft = ComboDraft();
        _profileRecording = new ComboRecording(draft.Settings, row.ComboId, draft.ProfileId);
        _profileRecordingRow = row;
        row.Message.Text = Text("Overlay.Control.Record.Releasing");
        ShowProfileCombos();
        _profileRecordTimer.Start();
    }

    /// <summary>One look at the controllers every 50 ms while a combo is being recorded here.</summary>
    private void OnProfileRecordTick()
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
            // Here a person is at the PC with the controller in hand: a good combo goes to the form
            // without another question. The overlay combo still has to be held once, as everywhere.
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
            case ComboRecordingStage.Saved when recording.Result is { } result:
                CancelProfileRecording();
                PutProfileCombos(ComboEdits.Find(result, recording.ProfileId)?.Controller);
                row.Message.Text = Text("Profiles.Combos.Pending");
                return;
            default:
                return;
        }
    }

    private void OnProfileComboUseGlobal(ProfileComboRow row)
    {
        CancelProfileRecording();
        var draft = ComboDraft();
        var changed = ComboEdits.UseGlobal(draft.Settings, row.ComboId, draft.ProfileId);

        // The profile's other combo may have the buttons of the global one: say it here, not at "Save".
        var combo = ComboEdits.InEffect(changed, row.ComboId, draft.ProfileId);
        var issues = ComboCheck.Check(combo.ToMask(), combo.HoldMs, ComboEdits.OtherInEffect(changed, row.ComboId, draft.ProfileId).ToMask());
        if (issues.Count > 0)
        {
            ShowProfileCombos();
            row.Message.Text = DescribeIssues(issues);
            return;
        }

        PutProfileCombos(draft.CombosIn(changed));
        row.Message.Text = string.Empty;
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

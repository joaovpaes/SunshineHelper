using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Overlay;

/// <summary>The three pages of the overlay's Controle screen.</summary>
public enum ControlPage
{
    /// <summary>One card per combo.</summary>
    Cards,

    /// <summary>What can be done with one combo.</summary>
    Combo,

    /// <summary>Where new buttons apply: only the profile in use, or all profiles.</summary>
    Scope,
}

/// <summary>One line of the overlay's Controle screen.</summary>
public enum ControlRowKind
{
    /// <summary>A combo's card; A opens its page.</summary>
    Open,

    /// <summary>The combo's hold time; left and right change it.</summary>
    HoldTime,

    /// <summary>Change the combo's buttons: asks where they apply when a profile is in use.</summary>
    Record,

    /// <summary>Record the combo for the profile in use.</summary>
    RecordForProfile,

    /// <summary>Record the global combo.</summary>
    RecordForAll,

    /// <summary>Drop the profile's own combo and use the global one.</summary>
    UseGlobal,

    /// <summary>Put the global combo back to the factory one.</summary>
    ResetGlobal,

    /// <summary>Turn the close-game combo on or off (global).</summary>
    ToggleCloseGame,
}

/// <param name="Kind">What the line does.</param>
/// <param name="ComboId">The combo it is about; null for <see cref="ControlRowKind.ToggleCloseGame"/>.</param>
public readonly record struct ControlRow(ControlRowKind Kind, string? ComboId);

/// <summary>What the window must do after a press or a reading on the Controle screen.</summary>
public enum ControlRequest
{
    None,

    /// <summary>Go back to the home screen.</summary>
    Back,

    /// <summary>Write <see cref="ControlModel.PendingEdit"/> to the settings now. The model
    /// ignores every press until <see cref="ControlModel.EditFinished"/>.</summary>
    Save,
}

/// <summary>Why a recording ended without saving, for the note on the screen.</summary>
public enum ControlNotice
{
    None,
    Cancelled,
    TimedOut,
    Disconnected,
    Aborted,
    NotConfirmed,
}

/// <summary>
/// The overlay's Controle screen (docs/adr/0020-combos-por-perfil-e-gravacao-pelo-overlay.md,
/// section 3 and addendum I31): a card per combo, then what can be done with the chosen one.
/// It owns the <see cref="ComboRecording"/> in progress. Pure: the window feeds it
/// presses (<see cref="Handle"/>) and, while a recording holds the buttons, the raw
/// controller (<see cref="Feed"/>), and writes the settings when it asks to
/// (<see cref="ControlRequest.Save"/>).
/// </summary>
public sealed class ControlModel
{
    private readonly TimeProvider _time;
    private readonly List<ControlRow> _rows = [];
    private AppSettings _settings;
    private string? _profileId;
    private ControlNotice _notice;

    public ControlModel(AppSettings settings, string? profileId, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _settings = settings;
        _profileId = ComboEdits.Find(settings, profileId)?.Id;
        _time = timeProvider ?? TimeProvider.System;
        Rebuild();
    }

    /// <summary>The settings the screen shows.</summary>
    public AppSettings Settings => _settings;

    /// <summary>The profile in use, when it still exists; null means only the global combos apply.</summary>
    public string? ProfileId => _profileId;

    /// <summary>The name of <see cref="ProfileId"/>.</summary>
    public string? ProfileName => ComboEdits.Find(_settings, _profileId)?.Name;

    public IReadOnlyList<ControlRow> Rows => _rows;

    /// <summary>The page on screen.</summary>
    public ControlPage Page { get; private set; }

    /// <summary>The combo of the page on screen; null on <see cref="ControlPage.Cards"/>.</summary>
    public string? ComboId { get; private set; }

    public int SelectedIndex { get; private set; }

    public ControlRow SelectedRow => _rows[SelectedIndex];

    /// <summary>The recording in progress, or null.</summary>
    public ComboRecording? Recording { get; private set; }

    /// <summary>True while a recording holds the controller's buttons: the window keeps the
    /// watcher's combos suspended, calls <see cref="Feed"/> and does not navigate.</summary>
    public bool SuspendsCombos => Recording?.SuspendsCombos == true;

    /// <summary>What <see cref="ControlRequest.Save"/> asked for: the change to make on the
    /// settings in use at that moment; null otherwise.</summary>
    public Func<AppSettings, AppSettings>? PendingEdit { get; private set; }

    /// <summary>A line for the log about <see cref="PendingEdit"/>.</summary>
    public string? PendingEditLog { get; private set; }

    /// <summary>True from the moment a save is asked for until <see cref="EditFinished"/>.</summary>
    public bool IsSaving => PendingEdit is not null;

    /// <summary>The settings in effect for a combo: the profile's own or the global one.</summary>
    public ComboSettings InEffect(string comboId) => ComboEdits.InEffect(_settings, comboId, _profileId);

    /// <summary>True when the combo in effect is the profile's own.</summary>
    public bool IsOwn(string comboId) => _profileId is not null && ComboEdits.HasOwn(_settings, comboId, _profileId);

    /// <summary>Whether the close-game combo is on (it is global).</summary>
    public bool CloseGameEnabled => _settings.Controller.CloseGame.Enabled;

    /// <summary>False for the rows of the close-game combo that mean nothing while it is off:
    /// they are drawn dimmed and the focus skips them.</summary>
    public bool IsEnabled(ControlRow row) =>
        CloseGameEnabled || Page != ControlPage.Combo || ComboId != ControllerSettings.CloseGameComboId || row.Kind == ControlRowKind.ToggleCloseGame;

    /// <summary>Goes back to the cards, for when the tab is left.</summary>
    public void ResetPage()
    {
        if (Recording is null)
        {
            Show(ControlPage.Cards, null);
        }
    }

    /// <summary>The note about how the last recording ended, once; <see cref="ControlNotice.None"/> after that.</summary>
    public ControlNotice TakeNotice()
    {
        var notice = _notice;
        _notice = ControlNotice.None;
        return notice;
    }

    /// <summary>Shows newer settings, or another profile (the session's profile is looked at
    /// once a second). Ignored while a recording or a save is on, so what is on screen does not
    /// move under the person's hands.</summary>
    public void Update(AppSettings settings, string? profileId)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (Recording is not null || IsSaving)
        {
            return;
        }

        ControlRow? selected = _rows.Count > 0 ? SelectedRow : null;
        _settings = settings;
        _profileId = ComboEdits.Find(settings, profileId)?.Id;
        Rebuild();

        if (selected is { } previous)
        {
            int index = _rows.IndexOf(previous);
            if (index >= 0)
            {
                SelectedIndex = index;
            }
        }

        if (!IsEnabled(SelectedRow))
        {
            SelectedIndex = 0;
        }
    }

    /// <summary>Applies one press while no recording holds the buttons.</summary>
    public ControlRequest Handle(NavInput input)
    {
        if (IsSaving)
        {
            return ControlRequest.None;
        }

        if (Recording is { } recording)
        {
            return HandleRecording(recording, input);
        }

        switch (input)
        {
            case NavInput.Up:
                Move(-1);
                return ControlRequest.None;
            case NavInput.Down:
                Move(1);
                return ControlRequest.None;
            case NavInput.Back:
                return GoBack();
            case NavInput.Left:
                return ChangeHold(-ComboEdits.HoldStepMs);
            case NavInput.Right:
                return ChangeHold(ComboEdits.HoldStepMs);
            case NavInput.Confirm:
                return IsEnabled(SelectedRow) ? Activate(SelectedRow) : ControlRequest.None;
            default:
                return ControlRequest.None;
        }
    }

    /// <summary>Takes the navigating controller on one tick while <see cref="SuspendsCombos"/>.</summary>
    public ControlRequest Feed(GamepadSample sample)
    {
        if (Recording is not { } recording || IsSaving)
        {
            return ControlRequest.None;
        }

        recording.Feed(sample);
        return Finish(recording);
    }

    /// <summary>Called by the window when the save it asked for finished.</summary>
    public void EditFinished(bool succeeded)
    {
        PendingEdit = null;
        PendingEditLog = null;
        if (!succeeded)
        {
            Rebuild();
        }
    }

    /// <summary>The overlay is closing or the session ended: a recording in progress ends without saving.</summary>
    public void AbortRecording()
    {
        if (Recording is not { } recording)
        {
            return;
        }

        recording.Abort();
        Finish(recording);
    }

    private ControlRequest HandleRecording(ComboRecording recording, NavInput input)
    {
        switch (recording.Stage)
        {
            case ComboRecordingStage.Proposed when input == NavInput.Confirm:
                recording.Save();
                return Finish(recording);
            case ComboRecordingStage.Proposed or ComboRecordingStage.Rejected when input == NavInput.X:
                recording.RecordAgain();
                return ControlRequest.None;
            case ComboRecordingStage.Rejected when input == NavInput.Confirm:
                recording.RecordAgain();
                return ControlRequest.None;
            case ComboRecordingStage.Proposed or ComboRecordingStage.Rejected when input == NavInput.Back:
                recording.Cancel();
                return Finish(recording);
            default:
                return ControlRequest.None;
        }
    }

    /// <summary>Takes in a recording that just ended: a saved one becomes a pending edit, a
    /// cancelled one becomes a note.</summary>
    private ControlRequest Finish(ComboRecording recording)
    {
        if (!recording.IsOver)
        {
            return ControlRequest.None;
        }

        Recording = null;
        if (recording.Stage != ComboRecordingStage.Saved)
        {
            _notice = recording.CancelReason switch
            {
                ComboRecordingCancelReason.TimedOut => ControlNotice.TimedOut,
                ComboRecordingCancelReason.Disconnected => ControlNotice.Disconnected,
                ComboRecordingCancelReason.NotConfirmed => ControlNotice.NotConfirmed,
                ComboRecordingCancelReason.Aborted => ControlNotice.Aborted,
                _ => ControlNotice.Cancelled,
            };
            return ControlRequest.None;
        }

        string comboId = recording.ComboId;
        string? profileId = recording.ProfileId;
        var combo = new ComboSettings { Buttons = ComboCheck.Split(recording.Recorded), HoldMs = recording.HoldMs };
        string where = profileId is null ? "global" : "profile '" + profileId + "'";
        return Ask(settings => ComboEdits.WithCombo(settings, comboId, combo, profileId), "recorded combo '" + comboId + "' (" + where + ")");
    }

    private ControlRequest Activate(ControlRow row)
    {
        if (row.Kind == ControlRowKind.ToggleCloseGame)
        {
            bool turnOn = !CloseGameEnabled;
            return Ask(
                settings => settings with { Controller = settings.Controller with { CloseGame = settings.Controller.CloseGame with { Enabled = turnOn } } },
                turnOn ? "close-game combo turned on" : "close-game combo turned off");
        }

        if (row.ComboId is not { } comboId)
        {
            return ControlRequest.None;
        }

        switch (row.Kind)
        {
            case ControlRowKind.Open:
                Show(ControlPage.Combo, comboId);
                return ControlRequest.None;
            case ControlRowKind.Record when _profileId is not null:
                Show(ControlPage.Scope, comboId);
                return ControlRequest.None;
            case ControlRowKind.Record:
                return StartRecording(comboId, null);
            case ControlRowKind.RecordForProfile when _profileId is not null:
                return StartRecording(comboId, _profileId);
            case ControlRowKind.RecordForAll:
                return StartRecording(comboId, null);
            case ControlRowKind.UseGlobal when _profileId is { } profileId:
                return Ask(settings => ComboEdits.UseGlobal(settings, comboId, profileId), "combo '" + comboId + "' of profile '" + profileId + "' back to the global one");
            case ControlRowKind.ResetGlobal:
                return Ask(settings => ComboEdits.ResetGlobal(settings, comboId), "global combo '" + comboId + "' back to the factory one");
            default:
                return ControlRequest.None;
        }
    }

    /// <summary>Starts a recording, leaving the screen on the combo's page for when it ends.</summary>
    private ControlRequest StartRecording(string comboId, string? profileId)
    {
        Show(ControlPage.Combo, comboId);
        SelectedIndex = _rows.IndexOf(new ControlRow(ControlRowKind.Record, comboId));
        Recording = new ComboRecording(_settings, comboId, profileId, _time);
        return ControlRequest.None;
    }

    private ControlRequest GoBack()
    {
        if (Page == ControlPage.Cards || ComboId is not { } comboId)
        {
            return ControlRequest.Back;
        }

        if (Page == ControlPage.Scope)
        {
            Show(ControlPage.Combo, comboId);
            SelectedIndex = _rows.IndexOf(new ControlRow(ControlRowKind.Record, comboId));
        }
        else
        {
            Show(ControlPage.Cards, null);
            SelectedIndex = _rows.IndexOf(new ControlRow(ControlRowKind.Open, comboId));
        }

        return ControlRequest.None;
    }

    private void Show(ControlPage page, string? comboId)
    {
        Page = page;
        ComboId = comboId;
        SelectedIndex = 0;
        Rebuild();
    }

    private void Move(int step)
    {
        int next = SelectedIndex + step;
        if (next >= 0 && next < _rows.Count && IsEnabled(_rows[next]))
        {
            SelectedIndex = next;
        }
    }

    private ControlRequest ChangeHold(int deltaMs)
    {
        ControlRow row = SelectedRow;
        if (row.Kind != ControlRowKind.HoldTime || row.ComboId is not { } comboId)
        {
            return ControlRequest.None;
        }

        string? profileId = _profileId;
        int current = ComboEdits.InEffect(_settings, comboId, profileId).HoldMs;
        int next = ComboEdits.InEffect(ComboEdits.ChangeHold(_settings, comboId, profileId, deltaMs), comboId, profileId).HoldMs;
        if (next == current)
        {
            return ControlRequest.None;
        }

        return Ask(settings => ComboEdits.ChangeHold(settings, comboId, profileId, deltaMs), "hold time of '" + comboId + "' changed by " + deltaMs.ToString(System.Globalization.CultureInfo.InvariantCulture) + " ms");
    }

    private ControlRequest Ask(Func<AppSettings, AppSettings> edit, string log)
    {
        PendingEdit = edit;
        PendingEditLog = log;
        return ControlRequest.Save;
    }

    private void Rebuild()
    {
        // Without a profile there is nothing to ask: the new buttons are for everyone.
        if (Page == ControlPage.Scope && _profileId is null)
        {
            Page = ControlPage.Combo;
            SelectedIndex = 0;
        }

        _rows.Clear();
        if (Page == ControlPage.Cards || ComboId is not { } comboId)
        {
            _rows.Add(new ControlRow(ControlRowKind.Open, ControllerSettings.OverlayComboId));
            _rows.Add(new ControlRow(ControlRowKind.Open, ControllerSettings.CloseGameComboId));
        }
        else if (Page == ControlPage.Scope)
        {
            _rows.Add(new ControlRow(ControlRowKind.RecordForProfile, comboId));
            _rows.Add(new ControlRow(ControlRowKind.RecordForAll, comboId));
        }
        else
        {
            if (comboId == ControllerSettings.CloseGameComboId)
            {
                _rows.Add(new ControlRow(ControlRowKind.ToggleCloseGame, null));
            }

            _rows.Add(new ControlRow(ControlRowKind.HoldTime, comboId));
            _rows.Add(new ControlRow(ControlRowKind.Record, comboId));
            if (IsOwn(comboId))
            {
                _rows.Add(new ControlRow(ControlRowKind.UseGlobal, comboId));
            }

            if (!IsFactory(comboId))
            {
                _rows.Add(new ControlRow(ControlRowKind.ResetGlobal, comboId));
            }
        }

        SelectedIndex = Math.Clamp(SelectedIndex, 0, _rows.Count - 1);
    }

    /// <summary>True when the global combo is already the factory one.</summary>
    private bool IsFactory(string comboId)
    {
        ComboSettings global = comboId == ControllerSettings.CloseGameComboId ? _settings.Controller.CloseGame.Combo : _settings.Controller.Overlay.Combo;
        ComboSettings factory = comboId == ControllerSettings.CloseGameComboId ? new CloseGameSettings().Combo : new OverlaySettings().Combo;
        return global.HoldMs == factory.HoldMs && global.ToMask() == factory.ToMask();
    }
}

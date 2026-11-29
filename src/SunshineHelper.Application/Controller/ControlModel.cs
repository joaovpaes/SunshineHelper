using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Controller;

/// <summary>One line of the overlay's Controle screen.</summary>
public enum ControlRowKind
{
    /// <summary>The combo's buttons and hold time; left and right change the time.</summary>
    HoldTime,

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
/// section 3): the two combos in effect, with where each one comes from, and what can be done
/// with it. It owns the <see cref="ComboRecording"/> in progress. Pure: the window feeds it
/// presses (<see cref="Handle"/>) and, while a recording holds the buttons, the raw
/// controller (<see cref="Feed"/>), and writes the settings when it asks to
/// (<see cref="ControlRequest.Save"/>).
/// </summary>
public sealed class ControlModel
{
    private static readonly string[] _comboIds = [ControllerSettings.CloseGameComboId, ControllerSettings.OverlayComboId];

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
                SelectedIndex = Math.Max(0, SelectedIndex - 1);
                return ControlRequest.None;
            case NavInput.Down:
                SelectedIndex = Math.Min(_rows.Count - 1, SelectedIndex + 1);
                return ControlRequest.None;
            case NavInput.Back:
                return ControlRequest.Back;
            case NavInput.Left:
                return ChangeHold(-ComboEdits.HoldStepMs);
            case NavInput.Right:
                return ChangeHold(ComboEdits.HoldStepMs);
            case NavInput.Confirm:
                return Activate(SelectedRow);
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
            case ControlRowKind.RecordForProfile when _profileId is not null:
                Recording = new ComboRecording(_settings, comboId, _profileId, _time);
                return ControlRequest.None;
            case ControlRowKind.RecordForAll:
                Recording = new ComboRecording(_settings, comboId, null, _time);
                return ControlRequest.None;
            case ControlRowKind.UseGlobal when _profileId is { } profileId:
                return Ask(settings => ComboEdits.UseGlobal(settings, comboId, profileId), "combo '" + comboId + "' of profile '" + profileId + "' back to the global one");
            case ControlRowKind.ResetGlobal:
                return Ask(settings => ComboEdits.ResetGlobal(settings, comboId), "global combo '" + comboId + "' back to the factory one");
            default:
                return ControlRequest.None;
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
        _rows.Clear();
        foreach (string comboId in _comboIds)
        {
            _rows.Add(new ControlRow(ControlRowKind.HoldTime, comboId));
            if (_profileId is not null)
            {
                _rows.Add(new ControlRow(ControlRowKind.RecordForProfile, comboId));
            }

            _rows.Add(new ControlRow(ControlRowKind.RecordForAll, comboId));
            if (IsOwn(comboId))
            {
                _rows.Add(new ControlRow(ControlRowKind.UseGlobal, comboId));
            }

            if (!IsFactory(comboId))
            {
                _rows.Add(new ControlRow(ControlRowKind.ResetGlobal, comboId));
            }
        }

        _rows.Add(new ControlRow(ControlRowKind.ToggleCloseGame, null));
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

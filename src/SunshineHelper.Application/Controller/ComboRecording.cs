using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Controller;

/// <summary>Where a recording on the overlay is.</summary>
public enum ComboRecordingStage
{
    /// <summary>Waiting for every button to be let go (the button that chose "Record" does
    /// not belong to the combo).</summary>
    Releasing,

    /// <summary>"Press and hold the buttons of the new combo."</summary>
    Waiting,

    /// <summary>Buttons are held; every button seen goes into the combo.</summary>
    Pressing,

    /// <summary>A combo that follows the rules was recorded: Save, Record again or Cancel.</summary>
    Proposed,

    /// <summary>The recorded combo breaks a rule (<see cref="ComboRecording.Issues"/>):
    /// Record again or Cancel.</summary>
    Rejected,

    /// <summary>The new overlay combo has to be held once before it is kept.</summary>
    Confirming,

    /// <summary>Done: <see cref="ComboRecording.Result"/> holds the settings to write.</summary>
    Saved,

    /// <summary>Done without changing anything (<see cref="ComboRecording.CancelReason"/>).</summary>
    Cancelled,
}

/// <summary>Why a recording ended without saving.</summary>
public enum ComboRecordingCancelReason
{
    None,

    /// <summary>The person chose Cancel.</summary>
    ByUser,

    /// <summary>Nothing was pressed (or let go) for <see cref="ComboRecording.IdleTimeout"/>.</summary>
    TimedOut,

    /// <summary>The controller went away.</summary>
    Disconnected,

    /// <summary>The overlay closed or the session ended.</summary>
    Aborted,

    /// <summary>The new overlay combo was not held within <see cref="ComboRecording.ConfirmTimeout"/>;
    /// the previous one stays.</summary>
    NotConfirmed,
}

/// <summary>
/// Recording a combo with the controller that navigates the overlay
/// (docs/adr/0020-combos-por-perfil-e-gravacao-pelo-overlay.md, sections 4 and 5). Pure: the
/// overlay feeds it the navigating controller on each tick and reads <see cref="Stage"/>; it
/// never writes settings itself — <see cref="Result"/> is what to save once <see cref="Stage"/>
/// is <see cref="ComboRecordingStage.Saved"/>.
/// </summary>
/// <remarks>
/// <para>While <see cref="SuspendsCombos"/> is true the caller keeps the watcher's combos
/// suspended and the overlay does not navigate. During <see cref="ComboRecordingStage.Confirming"/>
/// the new overlay combo is only "provisional": nothing is written until it is held, so a crash
/// or a missed confirmation leaves the previous combo in the file.</para>
/// <para>The new combo keeps the hold time of the combo it replaces; the hold time is changed
/// apart, with <see cref="ComboEdits.ChangeHold"/>.</para>
/// </remarks>
public sealed class ComboRecording
{
    /// <summary>How long the recording waits for the buttons to be let go, or for the first
    /// button, before giving up.</summary>
    public static readonly TimeSpan IdleTimeout = TimeSpan.FromSeconds(10);

    /// <summary>How long the person has to hold a new overlay combo to keep it.</summary>
    public static readonly TimeSpan ConfirmTimeout = TimeSpan.FromSeconds(15);

    private readonly AppSettings _settings;
    private readonly TimeProvider _time;
    private readonly long _startedAt;
    private readonly ComboRecorder _recorder = new();
    private readonly int _holdMs;

    private TimeSpan _deadline;
    private ComboHoldMeter? _meter;
    private AppSettings? _candidate;

    /// <param name="settings">The settings in use now.</param>
    /// <param name="comboId"><see cref="ControllerSettings.OverlayComboId"/> or
    /// <see cref="ControllerSettings.CloseGameComboId"/>.</param>
    /// <param name="profileId">The profile to record for; null (or a profile that does not
    /// exist) records the global combo.</param>
    /// <param name="timeProvider">The clock; the system one when null.</param>
    public ComboRecording(AppSettings settings, string comboId, string? profileId, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(comboId);

        _settings = settings;
        _time = timeProvider ?? TimeProvider.System;
        _startedAt = _time.GetTimestamp();
        ComboId = comboId;
        ProfileId = ComboEdits.Find(settings, profileId)?.Id;
        _holdMs = ComboEdits.InEffect(settings, comboId, ProfileId).HoldMs;
        StartOver();
    }

    /// <summary>The combo being recorded.</summary>
    public string ComboId { get; }

    /// <summary>The profile the combo is for; null for the global combo.</summary>
    public string? ProfileId { get; }

    public ComboRecordingStage Stage { get; private set; }

    /// <summary>The buttons recorded so far (the whole combo from <see cref="ComboRecordingStage.Proposed"/> on).</summary>
    public GamepadButtons Recorded => _recorder.Recorded;

    /// <summary>The hold time the new combo gets.</summary>
    public int HoldMs => _holdMs;

    /// <summary>What is wrong with the recorded combo, in <see cref="ComboRecordingStage.Rejected"/>.</summary>
    public IReadOnlyList<ComboIssue> Issues { get; private set; } = [];

    /// <summary>With <see cref="ComboIssue.SameAsOtherInProfile"/>: the name of that profile.</summary>
    public string? ConflictProfileName { get; private set; }

    /// <summary>In <see cref="ComboRecordingStage.Confirming"/>: how much of the hold is done, 0 to 1.</summary>
    public double ConfirmProgress { get; private set; }

    /// <summary>The settings to save, once <see cref="Stage"/> is <see cref="ComboRecordingStage.Saved"/>.</summary>
    public AppSettings? Result { get; private set; }

    public ComboRecordingCancelReason CancelReason { get; private set; }

    /// <summary>True while the watcher's combos must stay suspended and the overlay must not
    /// navigate: the controller's buttons belong to the recording.</summary>
    public bool SuspendsCombos => Stage is ComboRecordingStage.Releasing
        or ComboRecordingStage.Waiting
        or ComboRecordingStage.Pressing
        or ComboRecordingStage.Confirming;

    /// <summary>True once the recording ended, saved or not.</summary>
    public bool IsOver => Stage is ComboRecordingStage.Saved or ComboRecordingStage.Cancelled;

    /// <summary>Time left before the current wait gives up, while there is one.</summary>
    public TimeSpan? TimeLeft
    {
        get
        {
            if (Stage is not (ComboRecordingStage.Releasing or ComboRecordingStage.Waiting or ComboRecordingStage.Confirming))
            {
                return null;
            }

            TimeSpan left = _deadline - Now;
            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }
    }

    private TimeSpan Now => _time.GetElapsedTime(_startedAt);

    /// <summary>Takes the navigating controller on one tick.</summary>
    public void Feed(GamepadSample sample)
    {
        if (!SuspendsCombos)
        {
            return;
        }

        if (!sample.Connected)
        {
            End(Stage == ComboRecordingStage.Confirming
                ? ComboRecordingCancelReason.NotConfirmed
                : ComboRecordingCancelReason.Disconnected);
            return;
        }

        TimeSpan now = Now;
        GamepadButtons buttons = sample.Buttons & GamepadButtonMask.AllDigital;
        switch (Stage)
        {
            case ComboRecordingStage.Releasing:
                if (buttons == GamepadButtons.None)
                {
                    Stage = ComboRecordingStage.Waiting;
                    _deadline = now + IdleTimeout;
                }
                else if (now >= _deadline)
                {
                    End(ComboRecordingCancelReason.TimedOut);
                }

                break;

            case ComboRecordingStage.Waiting:
                if (buttons != GamepadButtons.None)
                {
                    Stage = ComboRecordingStage.Pressing;
                    _recorder.Feed(buttons);
                }
                else if (now >= _deadline)
                {
                    End(ComboRecordingCancelReason.TimedOut);
                }

                break;

            case ComboRecordingStage.Pressing:
                _recorder.Feed(buttons);
                if (_recorder.IsFinished)
                {
                    Judge();
                }

                break;

            case ComboRecordingStage.Confirming:
                ConfirmProgress = _meter!.Update(buttons, now);
                if (_meter.Reached)
                {
                    Stage = ComboRecordingStage.Saved;
                    Result = _candidate;
                }
                else if (now >= _deadline)
                {
                    End(ComboRecordingCancelReason.NotConfirmed);
                }

                break;
        }
    }

    /// <summary>"Save" on a proposed combo: the close-game combo is done; the overlay combo
    /// still has to be held once (<see cref="ComboRecordingStage.Confirming"/>).</summary>
    public void Save()
    {
        if (Stage != ComboRecordingStage.Proposed)
        {
            return;
        }

        if (ComboId == ControllerSettings.OverlayComboId)
        {
            Stage = ComboRecordingStage.Confirming;
            _meter = new ComboHoldMeter(Recorded, TimeSpan.FromMilliseconds(_holdMs));
            ConfirmProgress = 0;
            _deadline = Now + ConfirmTimeout;
            return;
        }

        Stage = ComboRecordingStage.Saved;
        Result = _candidate;
    }

    /// <summary>"Record again", after a proposed or rejected combo.</summary>
    public void RecordAgain()
    {
        if (Stage is ComboRecordingStage.Proposed or ComboRecordingStage.Rejected)
        {
            StartOver();
        }
    }

    /// <summary>"Cancel": nothing is saved. During the confirmation, the previous overlay combo stays.</summary>
    public void Cancel() => End(Stage == ComboRecordingStage.Confirming
        ? ComboRecordingCancelReason.NotConfirmed
        : ComboRecordingCancelReason.ByUser);

    /// <summary>The overlay closed or the session ended: nothing is saved.</summary>
    public void Abort() => End(Stage == ComboRecordingStage.Confirming
        ? ComboRecordingCancelReason.NotConfirmed
        : ComboRecordingCancelReason.Aborted);

    private void StartOver()
    {
        _recorder.Reset();
        _meter = null;
        _candidate = null;
        Issues = [];
        ConflictProfileName = null;
        ConfirmProgress = 0;
        Stage = ComboRecordingStage.Releasing;
        _deadline = Now + IdleTimeout;
    }

    private void End(ComboRecordingCancelReason reason)
    {
        if (IsOver)
        {
            return;
        }

        Stage = ComboRecordingStage.Cancelled;
        CancelReason = reason;
        Result = null;
        _meter = null;
    }

    /// <summary>Checks the recorded combo with the rules of every combo, against the other
    /// combo in effect and, for a global combo, against the profiles' own combos.</summary>
    private void Judge()
    {
        GamepadButtons recorded = Recorded;
        GamepadButtons other = ComboEdits.OtherInEffect(_settings, ComboId, ProfileId).ToMask();
        var issues = new List<ComboIssue>(ComboCheck.Check(recorded, _holdMs, other));

        if (ProfileId is null && FindProfileConflict(recorded) is { } conflict)
        {
            issues.Add(ComboIssue.SameAsOtherInProfile);
            ConflictProfileName = conflict.Name;
        }

        var combo = new ComboSettings { Buttons = ComboCheck.Split(recorded), HoldMs = _holdMs };
        AppSettings candidate = ComboEdits.WithCombo(_settings, ComboId, combo, ProfileId);

        // The screens use the same rules as the file, but the file has the last word.
        if (issues.Count == 0 && !SettingsValidator.Validate(candidate).IsValid)
        {
            issues.Add(ComboIssue.NotAccepted);
        }

        if (issues.Count > 0)
        {
            Issues = issues;
            Stage = ComboRecordingStage.Rejected;
            return;
        }

        _candidate = candidate;
        Stage = ComboRecordingStage.Proposed;
    }

    /// <summary>A profile that would end up with the same buttons for both combos if the
    /// global combo became <paramref name="recorded"/>: one that keeps its own other combo
    /// with these buttons and has no own combo of this kind.</summary>
    private ClientProfile? FindProfileConflict(GamepadButtons recorded)
    {
        foreach (ClientProfile profile in _settings.Profiles)
        {
            if (ComboEdits.HasOwn(_settings, ComboId, profile.Id))
            {
                continue;
            }

            if (ComboEdits.OtherInEffect(_settings, ComboId, profile.Id).ToMask() == recorded &&
                ControllerSettings.IsFromProfile(profile, OtherId()))
            {
                return profile;
            }
        }

        return null;
    }

    private string OtherId() => ComboId == ControllerSettings.CloseGameComboId
        ? ControllerSettings.OverlayComboId
        : ControllerSettings.CloseGameComboId;
}

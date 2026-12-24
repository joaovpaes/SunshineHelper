using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>Recording and changing a combo from the Controle tab of the open overlay (REF1): who owns the buttons
/// meanwhile, what goes to the settings and what the note says.</summary>
public sealed class OverlayControlTests : OverlayHostTest
{
    private const GamepadButtons NewCombo = GamepadButtons.LeftShoulder | GamepadButtons.B;

    private ControlModel Control => Surface.Model!.Control!;

    private ControllerSettings Saved => Services.Settings.Current.Controller;

    /// <summary>Opens the overlay on the page of one combo. The close-game combo is on.</summary>
    /// <param name="holdMs">How long the overlay combo is held; null for the factory time.</param>
    private void OpenCombo(string comboId, int? holdMs = null)
    {
        Start();
        AppSettings settings = Services.Settings.Current;
        ControllerSettings controller = settings.Controller;
        Services.Settings.Publish(settings with
        {
            Controller = controller with
            {
                CloseGame = controller.CloseGame with { Enabled = true },
                Overlay = controller.Overlay with { Combo = controller.Overlay.Combo with { HoldMs = holdMs ?? controller.Overlay.Combo.HoldMs } },
            },
        });
        Host.Open();
        Step();
        GoTo(OverlayScreen.Control);
        Pick(row => row.ComboId == comboId);
        Control.Page.ShouldBe(ControlPage.Combo);
        Journal.Clear();
    }

    private void Pick(Func<ControlRow, bool> wanted)
    {
        MoveTo(wanted);
        Press(GamepadButtons.A);
    }

    private void MoveTo(Func<ControlRow, bool> wanted)
    {
        for (int i = 0; i < Control.Rows.Count && !wanted(Control.SelectedRow); i++)
        {
            Press(GamepadButtons.DPadDown);
        }

        wanted(Control.SelectedRow).ShouldBeTrue();
    }

    /// <summary>Starts recording the combo of every profile; the buttons belong to the recording from here on.</summary>
    private void StartRecording(string comboId, int? holdMs = null)
    {
        OpenCombo(comboId, holdMs);
        Pick(row => row.Kind == ControlRowKind.Record);
        Pick(row => row.Kind == ControlRowKind.RecordForAll);
        Step();
        Control.Recording!.Stage.ShouldBe(ComboRecordingStage.Waiting);
    }

    /// <summary>Holds the buttons and lets go. A button let go is seen one frame later: the overlay counts even the
    /// shortest press, so what was held since the last frame still counts in the next one.</summary>
    private void HoldAndLetGo(GamepadButtons combo)
    {
        Press(combo);
        Step();
    }

    private static GamepadButtons Mask(ComboSettings combo) => combo.ToMask();

    [Fact]
    public void A_recording_owns_the_buttons_and_A_saves_what_was_held()
    {
        StartRecording(ControllerSettings.CloseGameComboId);
        Services.SuspendedNow.ShouldBe(1);

        // LB would change the tab and B would go home: here they are the new combo.
        HoldAndLetGo(NewCombo);

        Surface.Model!.Screen.ShouldBe(OverlayScreen.Control);
        Control.Recording!.Stage.ShouldBe(ComboRecordingStage.Proposed);
        Services.SuspendedNow.ShouldBe(0);
        Mask(Saved.CloseGame.Combo).ShouldNotBe(NewCombo);

        Press(GamepadButtons.A);

        Mask(Saved.CloseGame.Combo).ShouldBe(NewCombo);
        Control.Recording.ShouldBeNull();
        Surface.View!.Note.ShouldBe("Overlay.Control.Saved");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Ok);
        Logged("controller settings saved: recorded combo 'closeGame' (global)").ShouldBeTrue();
    }

    [Fact]
    public void B_on_the_recorded_combo_changes_nothing()
    {
        StartRecording(ControllerSettings.CloseGameComboId);
        AppSettings before = Services.Settings.Current;
        HoldAndLetGo(NewCombo);

        Press(GamepadButtons.B);

        Services.Settings.Current.ShouldBeSameAs(before);
        Surface.Model!.Screen.ShouldBe(OverlayScreen.Control);
        Surface.View!.Note.ShouldBe("Overlay.Control.Notice.Cancelled");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Info);
    }

    [Fact]
    public void A_controller_that_goes_away_ends_the_recording_and_gives_the_combos_back()
    {
        StartRecording(ControllerSettings.CloseGameComboId);
        AppSettings before = Services.Settings.Current;

        Services.Gamepad.Connected = false;
        Step();

        Control.Recording.ShouldBeNull();
        Services.SuspendedNow.ShouldBe(0);
        Services.Settings.Current.ShouldBeSameAs(before);
        Surface.View!.Note.ShouldBe("Overlay.Control.Notice.Disconnected");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Warn);
    }

    [Fact]
    public void Closing_the_overlay_ends_the_recording_and_gives_the_combos_back()
    {
        StartRecording(ControllerSettings.CloseGameComboId);
        AppSettings before = Services.Settings.Current;

        Host.Close();

        Host.IsOpen.ShouldBeFalse();
        Services.SuspendedNow.ShouldBe(0);
        Services.Settings.Current.ShouldBeSameAs(before);
        Logged("combo recording ended without saving: Aborted").ShouldBeTrue();
    }

    [Fact]
    public void The_stream_ending_in_the_middle_of_a_recording_gives_the_combos_back()
    {
        StartRecording(ControllerSettings.CloseGameComboId);
        SessionStore.Content = null;

        Clock.Advance(TimeSpan.FromSeconds(1));
        Frame.Fire();

        Host.IsOpen.ShouldBeFalse();
        Services.SuspendedNow.ShouldBe(0);
        Journal.ShouldContain("unfreeze:200");
    }

    [Fact]
    public void A_new_overlay_combo_has_to_be_held_once_before_it_is_kept()
    {
        StartRecording(ControllerSettings.OverlayComboId);
        GamepadButtons before = Mask(Saved.Overlay.Combo);
        HoldAndLetGo(NewCombo);

        Press(GamepadButtons.A);

        Control.Recording!.Stage.ShouldBe(ComboRecordingStage.Confirming);
        Services.SuspendedNow.ShouldBe(1);
        Mask(Saved.Overlay.Combo).ShouldBe(before);

        Host.Close();

        Services.SuspendedNow.ShouldBe(0);
        Mask(Saved.Overlay.Combo).ShouldBe(before);
        Logged("combo recording ended without saving: NotConfirmed").ShouldBeTrue();
    }

    [Fact]
    public void Left_and_right_on_the_hold_time_save_at_once()
    {
        OpenCombo(ControllerSettings.OverlayComboId);
        int before = Saved.Overlay.Combo.HoldMs;
        MoveTo(row => row.Kind == ControlRowKind.HoldTime);

        Press(GamepadButtons.DPadRight);

        Saved.Overlay.Combo.HoldMs.ShouldBe(before + ComboEdits.HoldStepMs);
        Surface.View!.Note.ShouldBe("Overlay.Control.Saved");
    }

    [Fact]
    public void A_file_that_cannot_be_written_says_the_cause_and_the_tab_goes_on_working()
    {
        Desktop.Texts["Overlay.Control.SaveFailed"] = "failed: {0}";
        OpenCombo(ControllerSettings.OverlayComboId);
        int before = Saved.Overlay.Combo.HoldMs;
        MoveTo(row => row.Kind == ControlRowKind.HoldTime);
        Services.SaveError = new UnauthorizedAccessException("no");

        Press(GamepadButtons.DPadRight);

        Saved.Overlay.Combo.HoldMs.ShouldBe(before);
        Surface.View!.Note.ShouldBe("failed: " + FailureCause.Access);
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Warn);
        Warned("controller settings not saved").ShouldBeTrue();

        Services.SaveError = null;
        Press(GamepadButtons.DPadRight);
        Saved.Overlay.Combo.HoldMs.ShouldBe(before + ComboEdits.HoldStepMs);
    }

    [Fact]
    public void A_new_overlay_combo_whose_save_stops_halfway_gives_the_buttons_back()
    {
        // This save is asked by the recording, not by a press (D-OVERLAY-PRESO-NO-ERRO).
        StartRecording(ControllerSettings.OverlayComboId, holdMs: ComboSettings.MinHoldMs);
        HoldAndLetGo(NewCombo);
        Press(GamepadButtons.A);
        Services.SaveError = new NotSupportedException("broken");

        Services.Gamepad.Held = NewCombo;
        SpinWait.SpinUntil(
            () =>
            {
                Step();
                return Control.Recording is null;
            },
            TimeSpan.FromSeconds(10)).ShouldBeTrue();
        Services.Gamepad.Held = GamepadButtons.None;
        Step();

        Surface.View!.Note.ShouldBe("Overlay.Control.SaveFailed");
        Surface.View.Busy.ShouldBeFalse();
        for (int i = 0; i < 4 && Host.IsOpen; i++)
        {
            Press(GamepadButtons.B);
        }

        Host.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void Holding_the_new_overlay_combo_saves_it()
    {
        // The recording counts the hold on the clock of the PC, not on the one of the overlay: half a second for real.
        StartRecording(ControllerSettings.OverlayComboId, holdMs: ComboSettings.MinHoldMs);
        HoldAndLetGo(NewCombo);
        Press(GamepadButtons.A);

        Services.Gamepad.Held = NewCombo;
        SpinWait.SpinUntil(
            () =>
            {
                Step();
                return Control.Recording is null;
            },
            TimeSpan.FromSeconds(10)).ShouldBeTrue();

        Mask(Saved.Overlay.Combo).ShouldBe(NewCombo);
        Surface.View!.Note.ShouldBe("Overlay.Control.Saved");
        Surface.Model!.Screen.ShouldBe(OverlayScreen.Control);
    }
}

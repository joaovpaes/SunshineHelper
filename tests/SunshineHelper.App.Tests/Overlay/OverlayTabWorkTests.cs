using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>The Windows and Controller tabs while something takes long or goes wrong halfway (REF2f): when the list is
/// read, what the buttons do meanwhile, and what is on screen before and after.</summary>
public sealed class OverlayTabWorkTests : OverlayHostTest
{
    private const int PlayniteWindow = 4000;

    private WindowsModel Windows => Surface.Model!.Windows!;

    [Fact]
    public void Coming_back_to_the_tab_reads_the_list_at_once_and_the_other_tabs_do_not_read_it()
    {
        OpenReady();
        GoTo(OverlayScreen.Windows);
        Press(GamepadButtons.RightShoulder);
        Surface.Model!.Screen.ShouldNotBe(OverlayScreen.Windows);
        int reads = Services.WindowList.Reads;
        Show(Other, OtherWindow);

        Clock.Advance(TimeSpan.FromSeconds(3));
        Step();
        Press(GamepadButtons.RightShoulder);
        Services.WindowList.Reads.ShouldBe(reads);

        Press(GamepadButtons.LeftShoulder);
        Services.Gamepad.Held = GamepadButtons.LeftShoulder;
        Step();

        Surface.Model.Screen.ShouldBe(OverlayScreen.Windows);
        Services.WindowList.Reads.ShouldBe(reads + 1);
        Windows.Windows.Count.ShouldBe(1);

        // And again right after, before the 2 seconds.
        Services.Gamepad.Held = GamepadButtons.None;
        Step();
        Press(GamepadButtons.RightShoulder);
        Services.Gamepad.Held = GamepadButtons.LeftShoulder;
        Step();
        Services.WindowList.Reads.ShouldBe(reads + 2);
    }

    [Fact]
    public void A_list_that_takes_long_is_not_read_twice()
    {
        OpenReady();
        int reads = Services.WindowList.Reads;
        SessionStore.HoldReads = true;
        GoTo(OverlayScreen.Windows);
        Press(GamepadButtons.RightShoulder);
        Press(GamepadButtons.LeftShoulder);
        Surface.Model!.Screen.ShouldBe(OverlayScreen.Windows);
        Services.WindowList.Reads.ShouldBe(reads);

        SessionStore.ReleaseReads();

        Services.WindowList.Reads.ShouldBe(reads + 1);
    }

    [Fact]
    public void A_newer_list_shows_without_a_button()
    {
        OpenReady();
        GoTo(OverlayScreen.Windows);
        Show(Other, OtherWindow);
        Clock.Advance(TimeSpan.FromSeconds(2));
        SessionStore.HoldReads = true;
        Step();
        OverlayView? before = Surface.View;
        Windows.Windows.ShouldBeEmpty();

        // The look at the session waits too, for the open game, so only the list can draw.
        Services.GameHold = new TaskCompletionSource();
        SessionStore.ReleaseReads();

        Windows.Windows.Count.ShouldBe(1);
        Surface.View.ShouldNotBeSameAs(before);
    }

    [Fact]
    public void While_the_A_that_chose_the_frozen_game_is_down_nothing_else_happens()
    {
        OpenReady();
        Show(Game, GameWindow);
        GoTo(OverlayScreen.Windows);
        Services.Gamepad.Held = GamepadButtons.A;
        Step();
        int reads = Services.WindowList.Reads;
        Journal.Clear();

        Services.Gamepad.Held = GamepadButtons.A | GamepadButtons.RightShoulder;
        Step();
        Surface.Model!.Screen.ShouldBe(OverlayScreen.Windows);
        Clock.Advance(TimeSpan.FromMilliseconds(2500));
        Step();
        Services.WindowList.Reads.ShouldBe(reads);
        Journal.ShouldBeEmpty();

        Services.Gamepad.Held = GamepadButtons.None;
        Clock.Advance(TimeSpan.FromMilliseconds(100));

        Journal.ShouldBe(["unfreeze:200", "restore:2000", "focus:2000", "surface:close"]);
    }

    [Fact]
    public void After_Windows_refuses_the_front_the_buttons_work_again()
    {
        OpenReady();
        Show(Other, OtherWindow);
        Desktop.Refused.Add(OtherWindow);
        GoTo(OverlayScreen.Windows);
        Press(GamepadButtons.A);
        Surface.View!.Busy.ShouldBeFalse();

        Press(GamepadButtons.B);

        Surface.Model!.Screen.ShouldBe(OverlayScreen.Home);
    }

    [Fact]
    public void Another_window_brought_forward_with_no_game_frozen_leaves_nothing_to_watch()
    {
        OpenReady(exceptGame: true);
        Show(Other, OtherWindow);
        GoTo(OverlayScreen.Windows);

        Press(GamepadButtons.A);

        Host.IsOpen.ShouldBeFalse();
        HoldTimer.Running.ShouldBeFalse();
    }

    [Fact]
    public void Closing_while_the_A_of_Back_to_Playnite_is_down_leaves_Playnite_where_it_is()
    {
        OpenWithPlaynite("Playnite.FullscreenApp");
        Select(OverlayItem.BackToPlaynite);
        Services.Gamepad.Held = GamepadButtons.A;
        Step();
        Services.Gamepad.Held = GamepadButtons.A | GamepadButtons.RightShoulder;
        Step();
        Surface.Model!.Screen.ShouldBe(OverlayScreen.Home);

        Host.Close();
        int reads = Services.WindowList.Reads;
        Services.Gamepad.Held = GamepadButtons.None;
        Clock.Advance(TimeSpan.FromMilliseconds(500));

        Host.IsOpen.ShouldBeFalse();
        Services.WindowList.Reads.ShouldBe(reads);
        Journal.ShouldNotContain("focus:4000");
        Journal.ShouldNotContain("restore:4000");
    }

    [Fact]
    public void Without_Playnite_open_the_buttons_go_on_working()
    {
        Start(playniteLauncher: true);
        Host.Open();
        Step();
        Choose(OverlayItem.BackToPlaynite);
        Surface.View!.Busy.ShouldBeFalse();

        Press(GamepadButtons.RightShoulder);

        Surface.Model!.Screen.ShouldNotBe(OverlayScreen.Home);
    }

    [Fact]
    public void Playnite_is_found_whatever_the_case_of_its_name()
    {
        OpenWithPlaynite("playnite.fullscreenapp");

        Choose(OverlayItem.BackToPlaynite);

        Journal.ShouldContain("focus:4000");
    }

    [Theory]
    [InlineData(GamepadButtons.X, "Overlay.Windows.Closing")]
    [InlineData(GamepadButtons.Y, "Overlay.Windows.Ending")]
    public void Closing_or_ending_is_told_on_screen_before_it_begins(GamepadButtons button, string note)
    {
        OpenReady();
        Show(Game, GameWindow);
        GoTo(OverlayScreen.Windows);
        Press(button);
        Windows.Confirming.ShouldNotBeNull();
        OverlayView? during = null;
        Services.Pauser.OnUnfreeze = () => during = Surface.View;

        Press(GamepadButtons.A);

        during!.Note.ShouldBe(note);
        during.Busy.ShouldBeTrue();
        Surface.View!.Busy.ShouldBeFalse();
    }

    [Fact]
    public void The_result_shows_without_a_button_even_when_the_list_cannot_be_read_again()
    {
        OpenReady();
        Show(Env.Start(400, "tool", Game.StartedAt), OtherWindow);
        GoTo(OverlayScreen.Windows);
        Press(GamepadButtons.X);
        SessionStore.HoldReads = true;
        Press(GamepadButtons.A);
        Surface.View!.Note.ShouldBe("Overlay.Windows.Closing");
        SessionStore.ThrowOnRead = new InvalidOperationException("no session");

        SessionStore.ReleaseReads();

        Surface.View!.Note.ShouldBe("Overlay.Windows.Result.Requested");
        Surface.View.Busy.ShouldBeFalse();
    }

    [Fact]
    public void Saving_a_combo_is_told_on_screen_and_its_end_shows_without_a_button()
    {
        OpenHoldTime();
        int before = HoldMs;
        OverlayView? during = null;
        Services.OnSave = () => during = Surface.View;
        TaskCompletionSource hold = Services.SaveHold = new TaskCompletionSource();

        Press(GamepadButtons.DPadRight);

        during!.Note.ShouldBe("Overlay.Control.Saving");
        during.Busy.ShouldBeTrue();

        hold.SetResult();

        Surface.View!.Note.ShouldBe("Overlay.Control.Saved");
        Surface.View.Busy.ShouldBeFalse();
        HoldMs.ShouldBe(before + ComboEdits.HoldStepMs);
    }

    [Fact]
    public void A_combo_that_could_not_be_saved_goes_to_the_log_with_what_it_was_and_why()
    {
        OpenHoldTime();
        Services.SaveError = new IOException("the file is in use");

        Press(GamepadButtons.DPadRight);

        string line = Services.Lines.Entries.Single(entry => entry.Message.StartsWith("controller settings not saved", StringComparison.Ordinal)).Message;
        line.ShouldEndWith("): the file is in use");
        line.ShouldContain("overlay");
    }

    /// <summary>The hold time of the overlay combo as the tab shows it.</summary>
    private int HoldMs => Surface.Model!.Control!.InEffect(ControllerSettings.OverlayComboId).HoldMs;

    /// <summary>The Controller tab on the hold time of the overlay combo.</summary>
    private void OpenHoldTime()
    {
        OpenReady();
        GoTo(OverlayScreen.Control);
        MoveTo(row => row.ComboId == ControllerSettings.OverlayComboId);
        Press(GamepadButtons.A);
        MoveTo(row => row.Kind == ControlRowKind.HoldTime);
    }

    private void MoveTo(Func<ControlRow, bool> wanted)
    {
        ControlModel control = Surface.Model!.Control!;
        for (int i = 0; i < control.Rows.Count && !wanted(control.SelectedRow); i++)
        {
            Press(GamepadButtons.DPadDown);
        }

        wanted(control.SelectedRow).ShouldBeTrue();
    }

    private void OpenWithPlaynite(string name)
    {
        Start(playniteLauncher: true);
        Show(Env.Start(100, name, Game.StartedAt.AddMinutes(-5)), PlayniteWindow);
        Host.Open();
        Step();
        Journal.Clear();
    }

    private void Select(OverlayItem item)
    {
        for (int i = 0; i < OverlayModel.Items.Count && Surface.Model!.Selected != item; i++)
        {
            Press(GamepadButtons.DPadDown);
        }

        Surface.Model!.Selected.ShouldBe(item);
    }
}

using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Protocol;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>What the overlay shows while the session or the settings are being changed, and what is left when the
/// answer comes (REF2d): the wait is on screen before the work begins, and the end shows without a button.</summary>
public sealed class OverlaySessionWorkTests : OverlayHostTest
{
    private const string Device = "Fire TV";

    private AdjustModel Adjust => Surface.Model!.Adjust!;

    [Fact]
    public void A_change_is_told_on_screen_before_it_begins()
    {
        OpenWithAPendingChange();
        OverlayView? during = null;
        Services.OnChange = () => during = Surface.View;

        Press(GamepadButtons.A);

        during!.Note.ShouldBe("Overlay.Applying");
        during.Busy.ShouldBeTrue();
    }

    [Fact]
    public void A_restore_is_told_on_screen_before_it_begins()
    {
        OpenReady();
        OverlayView? during = null;
        Services.RestoreAnswer = () =>
        {
            during = Surface.View;
            return new ChannelResponse { Ok = true };
        };
        Choose(OverlayItem.Restore);

        Press(GamepadButtons.A);

        during!.Note.ShouldBe("Overlay.Restoring");
        during.Busy.ShouldBeTrue();
    }

    [Fact]
    public void The_waits_of_a_change_and_of_a_restore_are_counted_apart_from_the_screens()
    {
        // Every step is one wait of 16 ms; only the ones that touch a change of the screen mode go apart.
        OpenWithAPendingChange();
        Services.Hold = new TaskCompletionSource();
        Press(GamepadButtons.A);
        Services.Hold.SetResult();
        Step();
        Step();
        Host.Close();
        Frames().ShouldContain("display changes 2 0 16");
        Services.Lines.Entries.Clear();

        Services.Hold = null;
        Host.Open();
        Step();
        Choose(OverlayItem.Restore);
        Services.Hold = new TaskCompletionSource();
        Press(GamepadButtons.A);
        Services.Hold.SetResult();
        Step();
        Step();
        Host.Close();
        Frames().ShouldContain("display changes 2 0 16");
    }

    [Fact]
    public void The_waits_of_the_switch_to_a_new_profile_are_counted_apart_from_the_screens()
    {
        OpenTheNewProfileQuestion();
        Services.Hold = new TaskCompletionSource();
        Press(GamepadButtons.A);
        Services.Hold.SetResult();
        Step();
        Step();

        Host.Close();

        Frames().ShouldContain("display changes 2 0 16");
    }

    [Fact]
    public void The_log_says_that_what_is_behind_a_frozen_game_was_covered()
    {
        OpenWithAPendingChange();
        Services.OnChange = () => Desktop.Screen = new Resolution(1920, 1080);

        Press(GamepadButtons.A);

        Logged("the resolution changed with the game frozen: covering what is behind the overlay").ShouldBeTrue();
    }

    [Fact]
    public void After_a_restore_only_a_stream_that_ends_later_closes_the_overlay()
    {
        OpenReady();
        Services.StreamEndCount = 3;
        Choose(OverlayItem.Restore);
        Press(GamepadButtons.A);

        Clock.Advance(TimeSpan.FromSeconds(1));
        Step();
        Host.IsOpen.ShouldBeTrue();

        Services.StreamEndCount = 4;
        Clock.Advance(TimeSpan.FromSeconds(1));
        Step();
        Host.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void Making_a_profile_is_told_on_screen_and_its_end_shows_without_a_button()
    {
        OpenTheNewProfileQuestion();
        OverlayView? during = null;
        Services.OnSave = () => during = Surface.View;
        TaskCompletionSource hold = Services.SaveHold = new TaskCompletionSource();

        Press(GamepadButtons.A);

        during!.Note.ShouldBe("Overlay.NewProfile.Creating");
        during.Busy.ShouldBeTrue();
        OverlayScreen screen = Surface.Model!.Screen;
        Press(GamepadButtons.RightShoulder);
        Surface.Model.Screen.ShouldBe(screen);

        hold.SetResult();

        Surface.View!.Note.ShouldBe("Overlay.NewProfile.Created");
        Surface.View.Busy.ShouldBeFalse();
    }

    [Fact]
    public void A_profile_that_cannot_be_written_says_the_cause()
    {
        Desktop.Texts["Overlay.NewProfile.Failed"] = "failed: {0}";
        OpenTheNewProfileQuestion();
        Services.SaveError = new IOException("the file is in use");

        Press(GamepadButtons.A);

        Surface.View!.Note.ShouldBe("failed: " + FailureCause.File);
    }

    [Fact]
    public void A_new_profile_that_cannot_hold_no_limit_leaves_the_session_changed_by_hand()
    {
        OpenTheNewProfileQuestion(fpsLimit: 0);

        Press(GamepadButtons.A);

        Adjust.Active.ProfileId.ShouldBe("fire-tv");
        Adjust.Active.Adjusted.ShouldBeTrue();
    }

    [Fact]
    public void A_profile_that_ends_being_made_in_the_next_opening_does_not_touch_a_session_not_read_yet()
    {
        OpenTheNewProfileQuestion();
        TaskCompletionSource hold = Services.SaveHold = new TaskCompletionSource();
        Press(GamepadButtons.A);
        Host.Close();
        Host.IsOpen.ShouldBeFalse();
        Host.Open();

        hold.SetResult();

        Services.Settings.Current.Profiles.Count.ShouldBe(3);
        Journal.ShouldNotContain(line => line.StartsWith("app:change", StringComparison.Ordinal));
        Warned("the session keeps the profile it had: no session").ShouldBeTrue();
        Surface.View!.Note.ShouldBe("Overlay.NewProfile.CreatedForNext");
    }

    [Fact]
    public void A_refusal_without_a_reason_goes_to_the_log_by_its_name()
    {
        OpenTheNewProfileQuestion();
        Services.ChangeStatus = SessionChangeStatus.Refused;

        Press(GamepadButtons.A);

        Warned("the session keeps the profile it had: Refused").ShouldBeTrue();
    }

    private string Frames() => Services.Lines.Entries.Single(entry => entry.Message.StartsWith("frames by screen", StringComparison.Ordinal)).Message;

    /// <summary>The overlay on the Settings tab with another resolution picked and not applied yet.</summary>
    private void OpenWithAPendingChange()
    {
        OpenReady();
        GoTo(OverlayScreen.Adjust);
        Press(GamepadButtons.DPadRight);
        Adjust.HasPending.ShouldBeTrue();
    }

    /// <summary>The "Create profile?" question on screen, for a device that streams with the default profile.</summary>
    private void OpenTheNewProfileQuestion(int? fpsLimit = null)
    {
        Start(fpsLimit: fpsLimit, clientName: Device);
        Services.Settings.Publish(Services.Settings.Current with { DefaultProfileId = "tv-4k" });
        Host.Open();
        Step();
        GoTo(OverlayScreen.Profiles);
        Press(GamepadButtons.DPadDown);
        Press(GamepadButtons.DPadDown);
        Press(GamepadButtons.A);
        Surface.Model!.NewProfile.ShouldNotBeNull();
        Journal.Clear();
    }
}

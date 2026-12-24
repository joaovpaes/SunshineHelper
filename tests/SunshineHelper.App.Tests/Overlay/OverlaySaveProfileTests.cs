using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>X on the Settings tab of the open overlay (REF1): saving what was changed by hand into the profile in
/// use (docs/adr/0023-salvar-no-perfil-pelo-overlay.md), and why it does not work now.</summary>
public sealed class OverlaySaveProfileTests : OverlayHostTest
{
    private ClientProfile InUse => Services.Settings.Current.Profiles[0];

    /// <summary>Opens the Settings tab. The profile follows the device, which asked for 60 frames per second.</summary>
    private void OpenTab(int? fpsLimit)
    {
        ClientRequest request = TestProfiles.Request();
        ActiveEnvironment active = ActiveEnvironment.FromProfile(TestProfiles.FollowClient(), request);
        Start();
        SessionStore.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, Game.StartedAt.AddMinutes(-1), [], "tv-4k", request.Name, request)
                .WithState(SessionState.Applied)
                .WithActive(active with { Environment = active.Environment with { FpsLimit = fpsLimit } }));
        Host.Open();
        Step();
        GoTo(OverlayScreen.Adjust);
    }

    /// <summary>Opens the tab with the "Save to profile?" question on screen: the session caps the frame rate at 30.</summary>
    private void OpenQuestion()
    {
        OpenTab(fpsLimit: 30);
        Press(GamepadButtons.X);
        Surface.Model!.Adjust!.SavePlan.ShouldNotBeNull();
        Journal.Clear();
    }

    [Fact]
    public void A_saves_the_value_in_the_profile_and_does_not_touch_the_session()
    {
        Desktop.Texts["Overlay.Adjust.Saved"] = "saved in {0}";
        OpenQuestion();

        Press(GamepadButtons.A);

        InUse.Display.FpsLimit.ShouldBe(new ProfileValue<int> { Mode = ProfileValueMode.Fixed, FixedValue = 30 });
        Surface.View!.Note.ShouldBe("saved in TV 4K");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Ok);
        Surface.Model!.Adjust!.SaveBlock.ShouldBe(AdjustSaveBlock.NothingToSave);
        Logged("adjust: saved to profile 'TV 4K': fps 30").ShouldBeTrue();
        Journal.ShouldBeEmpty();
    }

    [Fact]
    public void B_saves_nothing_and_stays_on_the_tab()
    {
        OpenQuestion();
        ClientProfile before = InUse;

        Press(GamepadButtons.B);

        InUse.ShouldBeSameAs(before);
        Surface.Model!.Screen.ShouldBe(OverlayScreen.Adjust);
        Surface.Model.Adjust!.SavePlan.ShouldBeNull();
    }

    [Fact]
    public void A_file_that_cannot_be_written_says_the_cause()
    {
        Desktop.Texts["Overlay.Adjust.SaveFailed"] = "failed: {0}";
        OpenQuestion();
        ClientProfile before = InUse;
        Services.SaveError = new IOException("the file is in use");

        Press(GamepadButtons.A);

        InUse.ShouldBeSameAs(before);
        Surface.View!.Note.ShouldBe("failed: " + FailureCause.File);
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Warn);
        Warned("adjust: not saved to profile").ShouldBeTrue();
    }

    [Fact]
    public void A_profile_deleted_on_the_pc_meanwhile_is_not_made_again()
    {
        OpenQuestion();
        Services.Settings.Publish(Services.Settings.Current with { Profiles = [Services.Settings.Current.Profiles[1]] });

        Press(GamepadButtons.A);

        Services.Settings.Current.Profiles.Count.ShouldBe(1);
        Surface.View!.Note.ShouldBe("Overlay.Adjust.SaveGone");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Warn);
        Warned("the profile is gone from the settings").ShouldBeTrue();
    }

    [Fact]
    public void The_same_value_saved_on_the_pc_meanwhile_leaves_nothing_to_save()
    {
        OpenQuestion();
        var saved = InUse with { Display = InUse.Display with { FpsLimit = new ProfileValue<int> { Mode = ProfileValueMode.Fixed, FixedValue = 30 } } };
        Services.Settings.Publish(Services.Settings.Current with { Profiles = [saved, Services.Settings.Current.Profiles[1]] });

        Press(GamepadButtons.A);

        InUse.ShouldBeSameAs(saved);
        Surface.View!.Note.ShouldBe("Overlay.Adjust.SaveNothing");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Info);
    }

    [Fact]
    public void X_with_nothing_changed_says_why_it_does_nothing()
    {
        OpenTab(fpsLimit: 60);

        Press(GamepadButtons.X);

        Surface.Model!.Adjust!.SavePlan.ShouldBeNull();
        Surface.View!.Note.ShouldBe("Overlay.Adjust.Block." + AdjustSaveBlock.NothingToSave);
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Info);
    }

    [Fact]
    public void X_with_only_no_limit_changed_says_a_profile_cannot_hold_it()
    {
        OpenTab(fpsLimit: 0);

        Press(GamepadButtons.X);

        Surface.View!.Note.ShouldBe("Overlay.Adjust.Block." + AdjustSaveBlock.NoLimitOnly);
    }

    [Fact]
    public void X_with_a_change_not_applied_yet_asks_to_apply_it_first()
    {
        OpenTab(fpsLimit: 60);
        Press(GamepadButtons.DPadRight);

        Press(GamepadButtons.X);

        Surface.View!.Note.ShouldBe("Overlay.Adjust.Block." + AdjustSaveBlock.Pending);
    }

    [Fact]
    public void Saving_in_the_profile_is_told_on_screen_and_its_end_shows_without_a_button()
    {
        OpenQuestion();
        OverlayView? during = null;
        Services.OnSave = () => during = Surface.View;
        TaskCompletionSource hold = Services.SaveHold = new TaskCompletionSource();

        Press(GamepadButtons.A);

        during!.Note.ShouldBe("Overlay.Adjust.Saving");
        during.Busy.ShouldBeTrue();
        Press(GamepadButtons.RightShoulder);
        Surface.Model!.Screen.ShouldBe(OverlayScreen.Adjust);

        hold.SetResult();

        Surface.View!.Note.ShouldBe("Overlay.Adjust.Saved");
        Surface.View.Busy.ShouldBeFalse();
    }

    [Fact]
    public void The_same_value_saved_meanwhile_is_no_longer_offered_and_the_log_says_why()
    {
        OpenQuestion();
        ClientProfile saved = InUse with { Display = InUse.Display with { FpsLimit = new ProfileValue<int> { Mode = ProfileValueMode.Fixed, FixedValue = 30 } } };
        Services.Settings.Publish(Services.Settings.Current with { Profiles = [saved, Services.Settings.Current.Profiles[1]] });

        Press(GamepadButtons.A);

        Surface.Model!.Adjust!.SaveBlock.ShouldBe(AdjustSaveBlock.NothingToSave);
        Logged("adjust: nothing to save, the profile already asks for these values").ShouldBeTrue();
    }
}

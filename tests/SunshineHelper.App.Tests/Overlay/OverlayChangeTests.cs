using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>A change of the settings in the middle of the session (REF1): what the overlay says when it went through,
/// went through with warnings or did not, and the line at the top of the screen.</summary>
public sealed class OverlayChangeTests : OverlayHostTest
{
    private AdjustModel Adjust => Surface.Model!.Adjust!;

    /// <summary>Opens the overlay on the Settings tab with another resolution picked and not applied yet.</summary>
    private void OpenWithAPendingChange()
    {
        OpenReady();
        GoTo(OverlayScreen.Adjust);
        Press(GamepadButtons.DPadRight);
        Adjust.HasPending.ShouldBeTrue();
        Journal.Clear();
    }

    [Fact]
    public void A_change_that_went_through_is_in_effect_and_counts_as_made_by_hand()
    {
        OpenWithAPendingChange();
        Resolution? picked = Adjust.PendingResolution;

        Press(GamepadButtons.A);

        Journal.ShouldBe(["app:change:tv-4k"]);
        Surface.View!.Note.ShouldBe("Overlay.Applied");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Ok);
        Adjust.HasPending.ShouldBeFalse();
        Adjust.Active.Environment.Resolution.ShouldBe(picked);
        Adjust.Active.Adjusted.ShouldBeTrue();
    }

    [Fact]
    public void A_change_with_warnings_counts_as_done_and_tells_each_one()
    {
        Desktop.Texts["Overlay.AppliedWithWarnings"] = "done, but: {0}";
        OpenWithAPendingChange();
        Services.ChangeNotices.Add(new UserNotice(UserNotice.HdrRefused));

        Press(GamepadButtons.A);

        Surface.View!.Note.ShouldBe("done, but: " + UserNotice.HdrRefused);
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Warn);
        Adjust.HasPending.ShouldBeFalse();
        Warned("change: done with warnings, profile 'tv-4k'").ShouldBeTrue();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_change_that_did_not_go_through_stays_pending_and_can_be_tried_again(bool throws)
    {
        OpenWithAPendingChange();
        Resolution? picked = Adjust.PendingResolution;
        Services.ChangeStatus = SessionChangeStatus.Refused;
        Services.ChangeMessage = "the display is busy";
        Services.OnChange = () =>
        {
            if (throws)
            {
                throw new InvalidOperationException("the display is busy");
            }
        };

        Press(GamepadButtons.A);

        Surface.View!.Note.ShouldBe("Overlay.ChangeFailed");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Warn);
        Surface.View.Busy.ShouldBeFalse();
        Adjust.HasPending.ShouldBeTrue();
        Adjust.PendingResolution.ShouldBe(picked);
        Warned("change: the display is busy").ShouldBeTrue();

        Services.ChangeStatus = SessionChangeStatus.Changed;
        Services.OnChange = null;
        Press(GamepadButtons.A);
        Adjust.HasPending.ShouldBeFalse();
    }

    [Fact]
    public void While_it_changes_the_buttons_do_nothing()
    {
        OpenWithAPendingChange();
        var hold = Services.Hold = new TaskCompletionSource();
        Press(GamepadButtons.A);

        Surface.View!.Busy.ShouldBeTrue();
        Surface.View.Note.ShouldBe("Overlay.Applying");
        Press(GamepadButtons.B);
        Press(GamepadButtons.A);
        Surface.Model!.Screen.ShouldBe(OverlayScreen.Adjust);
        Journal.ShouldBe(["app:change:tv-4k"]);

        hold.SetResult();

        Surface.View!.Busy.ShouldBeFalse();
        Press(GamepadButtons.B);
        Surface.Model.Screen.ShouldBe(OverlayScreen.Home);
    }

    [Fact]
    public void A_change_that_ends_after_the_overlay_closed_draws_nothing_and_leaves_the_front_alone()
    {
        OpenWithAPendingChange();
        var hold = Services.Hold = new TaskCompletionSource();
        Press(GamepadButtons.A);
        Host.Close();
        OverlayView? last = Surface.View;
        Journal.Clear();

        Services.OnChange = () => Desktop.Screen = new Resolution(1920, 1080);
        hold.SetResult();
        Clock.Advance(TimeSpan.FromSeconds(7));

        Surface.View.ShouldBeSameAs(last);
        Journal.ShouldBeEmpty();
    }

    [Fact]
    public void Without_taking_the_focus_a_change_does_not_ask_for_the_front()
    {
        OpenReady(takeFocus: false);
        GoTo(OverlayScreen.Adjust);
        Press(GamepadButtons.DPadRight);
        Journal.Clear();

        Press(GamepadButtons.A);
        Clock.Advance(TimeSpan.FromSeconds(3));

        Journal.ShouldBe(["app:change:tv-4k"]);
    }

    [Fact]
    public void Windows_keeping_the_front_after_a_change_is_only_logged()
    {
        OpenWithAPendingChange();
        Press(GamepadButtons.A);
        Desktop.Foreground = OtherWindow;
        Desktop.Refused.Add(FakeOverlayDesktop.OverlayHandle);

        Clock.Advance(TimeSpan.FromSeconds(1));

        Logged("Windows did not give the front back to the overlay after the change").ShouldBeTrue();
        Host.IsOpen.ShouldBeTrue();
    }

    /// <summary>The session on disk, with what is in effect changed by hand or not.</summary>
    private void Session(string? profileId, bool adjusted) =>
        SessionStore.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, Game.StartedAt.AddMinutes(-1), [], profileId, "Sala")
                .WithState(SessionState.Applied)
                .WithActive(ActiveEnvironment.FromProfile(TestProfiles.FollowClient(), TestProfiles.Request()) with { ProfileId = profileId, Adjusted = adjusted }));

    [Theory]
    [InlineData(false, "Sala / TV 4K · Overlay.Status.GamePaused")]
    [InlineData(true, "Sala / TV 4K · Overlay.Status.Adjusted · Overlay.Status.GamePaused")]
    public void The_line_at_the_top_has_the_device_the_profile_the_change_by_hand_and_the_pause(bool adjusted, string expected)
    {
        Desktop.Texts["Overlay.Status.ClientAndProfile"] = "{0} / {1}";
        Start();
        Session("tv-4k", adjusted);

        Host.Open();
        Step();

        Surface.View!.StatusText.ShouldBe(expected);
        Surface.View.StatusIdle.ShouldBeFalse();
    }

    [Fact]
    public void A_session_without_a_profile_only_says_it_streams()
    {
        Start(exceptGame: true);
        Session(profileId: null, adjusted: false);

        Host.Open();
        Step();

        Surface.View!.StatusText.ShouldBe("Overlay.Status.Streaming");
    }

    [Fact]
    public void Without_the_name_of_the_device_the_line_at_the_top_has_only_the_profile()
    {
        Desktop.Texts["Overlay.Status.Profile"] = "profile {0}";
        Start(exceptGame: true, clientName: string.Empty);
        Host.Open();
        Step();

        Surface.View!.StatusText.ShouldBe("profile TV 4K");
    }

    [Fact]
    public void With_the_profile_gone_the_line_at_the_top_only_says_it_streams()
    {
        Start(exceptGame: true);
        Services.Settings.Publish(Services.Settings.Current with { Profiles = [] });
        Host.Open();
        Step();

        Surface.View!.StatusText.ShouldBe("Overlay.Status.Streaming");
    }
}

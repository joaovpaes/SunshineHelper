using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>The look at the session once a second (REF2e): how often each thing is read, a session that changes or ends
/// halfway while the overlay is open, and a look that ends after the overlay closed.</summary>
public sealed class OverlayStatusWatchTests : OverlayHostTest
{
    private static readonly TimeSpan _second = TimeSpan.FromSeconds(1);

    [Fact]
    public void Looks_once_a_second_and_at_the_running_programs_every_two()
    {
        OpenWithEveryRow();
        Reads().ShouldBe("game 1, rtss 1, end-session 1, statistics 1");

        OverlayView last = Surface.View!;
        Step();
        Surface.View.ShouldBeSameAs(last);

        LookAgain();
        Surface.View.ShouldNotBeSameAs(last);
        Reads().ShouldBe("game 1, rtss 1, end-session 1, statistics 1");

        LookAgain();
        Reads().ShouldBe("game 2, rtss 2, end-session 1, statistics 2");
    }

    [Fact]
    public void The_next_opening_reads_everything_at_its_first_frame()
    {
        OpenWithEveryRow();
        Host.Close();
        Host.IsOpen.ShouldBeFalse();

        Host.Open();
        Step();

        Reads().ShouldBe("game 2, rtss 2, end-session 2, statistics 2");
        Surface.Model!.IsAvailable(OverlayItem.EndSession).ShouldBeTrue();
        Surface.Model.Rtss.ShouldBe(RtssWarning.CanOpen);
    }

    [Fact]
    public void A_look_that_takes_long_is_not_started_again()
    {
        Start();
        TaskCompletionSource hold = Services.GameHold = new TaskCompletionSource();
        Host.Open();
        Step();

        Clock.Advance(TimeSpan.FromSeconds(5));
        Step();
        Reads().ShouldBe("game 1");

        Services.GameHold = null;
        hold.SetResult();
        LookAgain();
        Reads().ShouldBe("game 2, rtss 1, end-session 1, statistics 1");
    }

    [Fact]
    public void A_look_that_ends_after_the_overlay_closed_says_nothing()
    {
        Start();
        Session(profileId: "gone");
        TaskCompletionSource hold = Services.GameHold = new TaskCompletionSource();
        Host.Open();
        Step();
        Host.Close();
        OverlayView? last = Surface.View;

        hold.SetResult();

        Surface.View.ShouldBeSameAs(last);
        Logged("profiles and adjustments are off").ShouldBeFalse();
    }

    [Fact]
    public void What_was_picked_and_not_applied_yet_outlives_the_next_look()
    {
        OpenReady();
        GoTo(OverlayScreen.Adjust);
        Press(GamepadButtons.DPadRight);
        AdjustModel picked = Surface.Model!.Adjust!;

        LookAgain();

        Surface.Model.Adjust.ShouldBeSameAs(picked);
        picked.HasPending.ShouldBeTrue();
    }

    [Fact]
    public void After_a_restore_the_card_no_longer_counts_the_stream()
    {
        OpenReady();
        Surface.View!.NowPlaying.ShouldNotBeNull();
        Choose(OverlayItem.Restore);
        Press(GamepadButtons.A);

        LookAgain();

        Surface.View!.NowPlaying.ShouldBeNull();
    }

    [Fact]
    public void A_session_that_only_has_its_profile_shows_it_at_the_top_and_in_the_combos()
    {
        Desktop.Texts["Overlay.Status.ClientAndProfile"] = "{0} / {1}";
        Start(exceptGame: true);
        Session(profileId: "quarto");

        Host.Open();
        Step();

        Surface.View!.StatusText.ShouldBe("Sala / Quarto");
        Surface.Model!.Control!.ProfileId.ShouldBe("quarto");
    }

    [Fact]
    public void The_profile_made_for_the_device_is_marked()
    {
        Start();
        ClientProfile own = Services.Settings.Current.Profiles[1] with { Match = new ClientMatchRule { ClientNames = ["Sala"] } };
        Services.Settings.Publish(Services.Settings.Current with { Profiles = [Services.Settings.Current.Profiles[0], own] });

        Host.Open();
        Step();

        Surface.Model!.Profiles!.Entries.Select(entry => entry.IsForThisDevice).ShouldBe([false, true]);
        Surface.Model.Profiles.Entries.Select(entry => entry.IsActive).ShouldBe([true, false]);
    }

    [Fact]
    public void A_session_that_could_not_be_undone_offers_no_change()
    {
        Start(fpsLimit: 60);
        Services.Rtss = RtssWarning.CanOpen;
        Services.RtssOsd = true;
        BreakSession();

        Host.Open();
        Step();

        Surface.Model!.Adjust.ShouldBeNull();
        Surface.Model.Rtss.ShouldBe(RtssWarning.None);
        Surface.Model.RtssOsd.ShouldBeNull();
        Surface.View!.NowPlaying.ShouldBeNull();
        Host.IsOpen.ShouldBeTrue();
    }

    [Fact]
    public void A_session_that_breaks_while_the_overlay_is_open_takes_the_rows_of_RTSS_away()
    {
        OpenWithEveryRow();
        Surface.Model!.Rtss.ShouldBe(RtssWarning.CanOpen);
        Surface.Model.RtssOsd.ShouldBe(true);
        BreakSession();

        LookAgain();

        Surface.Model.Rtss.ShouldBe(RtssWarning.None);
        Surface.Model.RtssOsd.ShouldBeNull();
    }

    [Fact]
    public void A_profile_that_leaves_the_frame_rate_alone_does_not_need_RTSS()
    {
        Start();
        ClientProfile leaves = Services.Settings.Current.Profiles[1];
        leaves = leaves with { Display = leaves.Display with { FpsLimit = new ProfileValue<int> { Mode = ProfileValueMode.Leave } } };
        Services.Settings.Publish(Services.Settings.Current with { Profiles = [Services.Settings.Current.Profiles[0], leaves] });
        Session(profileId: "quarto");
        Services.Rtss = RtssWarning.CanOpen;

        Host.Open();
        Step();

        Surface.Model!.Rtss.ShouldBe(RtssWarning.None);
    }

    [Fact]
    public void Statistics_just_changed_are_not_read_again_for_two_seconds()
    {
        OpenWithEveryRow();
        LookAgain();
        GoToRow(AdjustField.RtssOsd);
        Press(GamepadButtons.A);
        Surface.Model!.RtssOsd.ShouldBe(false);

        LookAgain();
        Services.Reads["statistics"].ShouldBe(1);

        LookAgain();
        Services.Reads["statistics"].ShouldBe(2);
    }

    [Theory]
    [InlineData(AdjustField.RtssOsd)]
    [InlineData(AdjustField.Mouse)]
    public void A_row_being_changed_shows_the_overlay_busy_before_it_asks(AdjustField row)
    {
        Start(hideCursor: true);
        Services.RtssOsd = true;
        Services.CursorHidden = true;
        Host.Open();
        Step();
        GoToRow(row);
        bool? busy = null;
        Services.OnRow = () => busy = Surface.View!.Busy;

        Press(GamepadButtons.A);

        busy.ShouldBe(true);
        Surface.View!.Busy.ShouldBeFalse();
    }

    [Fact]
    public void Opening_RTSS_is_told_before_it_is_asked_and_a_refusal_is_a_failure_even_with_RTSS_open()
    {
        Start(fpsLimit: 60);
        Services.Rtss = RtssWarning.CanOpen;
        Services.OpenRtssAccepted = false;
        Host.Open();
        Step();
        string? note = null;
        Services.OnRow = () =>
        {
            note = Surface.View!.Note;
            Services.Rtss = RtssWarning.None;
        };
        Press(GamepadButtons.DPadUp);

        Press(GamepadButtons.A);

        note.ShouldBe("Overlay.Rtss.Opening");
        Surface.View!.Note.ShouldBe("Overlay.Rtss.Failed");
    }

    private string Reads() => string.Join(", ", Services.Reads.Select(read => read.Key + " " + read.Value));

    /// <summary>One second later, one frame: the next look.</summary>
    private void LookAgain()
    {
        Clock.Advance(_second);
        Step();
    }

    private void OpenWithEveryRow()
    {
        Start(fpsLimit: 60);
        Services.Rtss = RtssWarning.CanOpen;
        Services.RtssOsd = true;
        Services.CanEnd = true;
        Host.Open();
        Step();
    }

    /// <summary>A session from before ADR 0018: it says which profile it is, not what is in effect.</summary>
    private void Session(string profileId) =>
        SessionStore.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, Game.StartedAt.AddMinutes(-1), [], profileId, "Sala").WithState(SessionState.Applied));

    /// <summary>The PC could not be put back at the end of the session.</summary>
    private void BreakSession() =>
        SessionStore.Content = SessionSnapshotSerializer.Serialize(SessionSnapshotSerializer.Deserialize(SessionStore.Content!).WithState(SessionState.RevertFailed));

    private void GoToRow(AdjustField row)
    {
        GoTo(OverlayScreen.Adjust);
        for (int i = 0; i < 5 && Surface.Model!.Adjust!.Selected != row; i++)
        {
            Press(GamepadButtons.DPadDown);
        }

        Surface.Model!.Adjust!.Selected.ShouldBe(row);
    }
}

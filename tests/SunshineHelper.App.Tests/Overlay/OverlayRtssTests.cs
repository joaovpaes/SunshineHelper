using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>The "RTSS is closed" row of the home screen (E27b): only while
/// the profile in use caps the frame rate.</summary>
public sealed class OverlayRtssTests : OverlayHostTest
{
    [Theory]
    [InlineData(0, RtssWarning.CanOpen, RtssWarning.None)]
    [InlineData(60, RtssWarning.None, RtssWarning.None)]
    [InlineData(60, RtssWarning.CanOpen, RtssWarning.CanOpen)]
    [InlineData(60, RtssWarning.CannotOpen, RtssWarning.CannotOpen)]
    public void The_row_depends_on_the_cap_and_rtss(int? cap, RtssWarning rtss, RtssWarning expected)
    {
        Start(fpsLimit: cap);
        Services.Rtss = rtss;
        Host.Open();
        Step();

        Surface.Model!.Rtss.ShouldBe(expected);
    }

    /// <summary>Opens the overlay with the "RTSS is closed" row on screen and presses A on it.</summary>
    private void AskToOpenRtss()
    {
        Start(fpsLimit: 60);
        Services.Rtss = RtssWarning.CanOpen;
        Host.Open();
        Step();
        Journal.Clear();
        Press(GamepadButtons.DPadUp);
        Surface.Model!.Selected.ShouldBe(OverlayItem.OpenRtss);
        Press(GamepadButtons.A);
    }

    [Fact]
    public void A_starts_RTSS_waits_2_seconds_and_takes_the_row_away()
    {
        AskToOpenRtss();
        Journal.ShouldBe(["app:open-rtss"]);
        Surface.View!.Busy.ShouldBeTrue();
        Surface.View.Note.ShouldBe("Overlay.Rtss.Opening");

        Services.Rtss = RtssWarning.None;
        Clock.Advance(TimeSpan.FromSeconds(2));

        Surface.View!.Busy.ShouldBeFalse();
        Surface.View.Note.ShouldBe("Overlay.Rtss.Opened");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Ok);
        Surface.Model!.IsVisible(OverlayItem.OpenRtss).ShouldBeFalse();
        Surface.Model.Selected.ShouldBe(OverlayItem.BackToPlaynite);
    }

    [Fact]
    public void RTSS_that_does_not_show_up_is_a_warning_and_the_row_stays()
    {
        AskToOpenRtss();

        Clock.Advance(TimeSpan.FromSeconds(2));

        Surface.View!.Note.ShouldBe("Overlay.Rtss.Failed");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Warn);
        Surface.Model!.IsVisible(OverlayItem.OpenRtss).ShouldBeTrue();
        Warned("RTSS did not open from the overlay; the request was accepted").ShouldBeTrue();
    }

    [Fact]
    public void A_refused_request_does_not_wait()
    {
        Start(fpsLimit: 60);
        Services.OpenRtssAccepted = false;
        Services.Rtss = RtssWarning.CanOpen;
        Host.Open();
        Step();
        Press(GamepadButtons.DPadUp);

        Press(GamepadButtons.A);

        Surface.View!.Busy.ShouldBeFalse();
        Surface.View.Note.ShouldBe("Overlay.Rtss.Failed");
        Warned("the request was refused").ShouldBeTrue();
    }

    [Fact]
    public void A_session_that_only_says_its_profile_caps_the_frame_rate_when_the_profile_does()
    {
        Start();
        SessionStore.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, Game.StartedAt.AddMinutes(-1), [], "tv-4k", "Sala")
                .WithState(SessionState.Applied));
        Services.Rtss = RtssWarning.CanOpen;

        Host.Open();
        Step();

        Surface.Model!.Rtss.ShouldBe(RtssWarning.CanOpen);
    }
}

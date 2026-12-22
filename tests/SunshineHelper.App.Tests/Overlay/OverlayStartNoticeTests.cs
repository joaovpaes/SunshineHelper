using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>PV10 (I29): what did not work at the start of the stream shows the first time the overlay opens, once, in a
/// place of its own at the top of the home screen (D-OVERLAY-AVISO-INICIO).</summary>
public sealed class OverlayStartNoticeTests : OverlayHostTest
{
    [Fact]
    public void The_first_opening_tells_what_did_not_work_at_the_start()
    {
        Desktop.Texts["Overlay.StartWarnings"] = "start: {0}";
        Desktop.Texts["Notice.NotChanged"] = "no {0}.";
        Desktop.Texts["Notice.Module.fps"] = "fps";
        Desktop.Texts["Notice.Fps.NoRtss"] = "no rtss.";
        Start();
        Services.StartNotices.AddRange([new UserNotice(UserNotice.NotChanged, "fps"), new UserNotice(UserNotice.FpsNoRtss)]);

        Host.Open();
        Step();

        Host.Probe.StartNote.ShouldBe("start: no fps. no rtss.");
        Surface.View!.StartNote.ShouldBe("start: no fps. no rtss.");
        Surface.View!.Note.ShouldBeNull();
        Warned("start notices shown").ShouldBeTrue();
    }

    [Fact]
    public void The_next_opening_does_not_tell_it_again()
    {
        Start();
        Services.StartNotices.Add(new UserNotice(UserNotice.NotChanged, "fps"));
        Host.Open();
        Step();
        Press(GamepadButtons.B);
        Host.IsOpen.ShouldBeFalse();

        Host.Open();
        Step();

        Surface.View!.StartNote.ShouldBeNull();
    }

    [Fact]
    public void A_pause_that_fails_in_the_same_opening_does_not_take_its_place()
    {
        Start();
        Services.StartNotices.Add(new UserNotice(UserNotice.NotChanged, "fps"));
        Services.Pauser.FreezeResult = ProcessPauseResult.Failed;

        Host.Open();
        Step();

        Surface.View!.StartNote.ShouldNotBeNull();
        Surface.View!.Note.ShouldBe("Overlay.Note.NotPausedFailed");
    }

    [Fact]
    public void A_pause_that_ends_late_takes_away_only_its_own_note()
    {
        Start();
        Services.StartNotices.Add(new UserNotice(UserNotice.NotChanged, "fps"));
        var hold = Services.PausedStore.Hold = new TaskCompletionSource();
        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(300));
        Surface.View!.Note.ShouldBe("Overlay.Note.NotPausedSlow");

        hold.SetResult();
        Step();

        Surface.View!.Note.ShouldBeNull();
        Surface.View!.StartNote.ShouldNotBeNull();
    }

    [Fact]
    public void A_profile_applied_from_the_overlay_takes_it_away()
    {
        Start();
        Services.StartNotices.Add(new UserNotice(UserNotice.NotChanged, "fps"));
        Host.Open();
        Step();
        GoTo(OverlayScreen.Profiles);
        Surface.View!.StartNote.ShouldNotBeNull();

        Press(GamepadButtons.DPadDown);
        Press(GamepadButtons.A);

        Surface.View!.Note.ShouldBe("Overlay.Applied");
        Surface.View!.StartNote.ShouldBeNull();
    }

    [Fact]
    public void Without_a_problem_at_the_start_there_is_no_note()
    {
        Start();

        Host.Open();
        Step();

        Surface.View!.StartNote.ShouldBeNull();
        Surface.View!.Note.ShouldBeNull();
    }
}

using Shouldly;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>PV10 (I29): what did not work at the start of the stream shows the first time the overlay opens, once.</summary>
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

        Host.Probe.Note.ShouldBe("start: no fps. no rtss.");
        Host.Probe.NoteKind.ShouldBe(OverlayNoteKind.Warn);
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

        Host.Probe.Note.ShouldBeNull();
    }

    [Fact]
    public void Without_a_problem_at_the_start_there_is_no_note()
    {
        Start();

        Host.Open();
        Step();

        Host.Probe.Note.ShouldBeNull();
    }
}

using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Protocol;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>"Restore now" from the open overlay (REF1): the question, the wait and a restore that does not go well.</summary>
public sealed class OverlayRestoreTests : OverlayHostTest
{
    [Fact]
    public void A_restores_and_says_so()
    {
        Start();
        Services.StartNotices.Add(new UserNotice(UserNotice.NotChanged, "fps"));
        Host.Open();
        Step();

        Choose(OverlayItem.Restore);
        Press(GamepadButtons.A);

        Surface.View!.Note.ShouldBe("Overlay.Restored");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Ok);
        Surface.View.StatusText.ShouldBe("Overlay.Status.Restored");
        Surface.View.StatusIdle.ShouldBeTrue();
        Surface.View.StartNote.ShouldBeNull();
        Surface.Model!.IsAvailable(OverlayItem.Restore).ShouldBeFalse();
        Logged("restore now: done").ShouldBeTrue();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_restore_that_fails_warns_and_can_be_asked_again(bool throws)
    {
        OpenReady();
        Services.RestoreAnswer = () => throws
            ? throw new InvalidOperationException("the display is busy")
            : new ChannelResponse { Ok = false, Error = "the display is busy" };

        Choose(OverlayItem.Restore);
        Press(GamepadButtons.A);

        Surface.View!.Note.ShouldBe("Overlay.RestoreFailed");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Warn);
        Surface.Model!.Restored.ShouldBeFalse();
        Warned("restore now: the display is busy").ShouldBeTrue();

        Services.RestoreAnswer = () => new ChannelResponse { Ok = true };
        Choose(OverlayItem.Restore);
        Press(GamepadButtons.A);

        Surface.Model.Restored.ShouldBeTrue();
    }

    [Fact]
    public void While_it_restores_the_buttons_do_nothing()
    {
        OpenReady();
        var hold = Services.Hold = new TaskCompletionSource();
        Choose(OverlayItem.Restore);
        Press(GamepadButtons.A);

        Surface.View!.Busy.ShouldBeTrue();
        Surface.View.Note.ShouldBe("Overlay.Restoring");
        Press(GamepadButtons.B);
        Press(GamepadButtons.RightShoulder);
        Surface.Model!.Screen.ShouldBe(OverlayScreen.Problem);
        Host.IsOpen.ShouldBeTrue();

        hold.SetResult();

        Surface.View!.Busy.ShouldBeFalse();
        Surface.View.Note.ShouldBe("Overlay.Restored");
        Press(GamepadButtons.B);
        Surface.Model.Screen.ShouldBe(OverlayScreen.Home);
    }

    [Fact]
    public void A_restore_that_ends_after_the_overlay_closed_draws_nothing()
    {
        OpenReady();
        var hold = Services.Hold = new TaskCompletionSource();
        Choose(OverlayItem.Restore);
        Press(GamepadButtons.A);
        Host.Close();
        OverlayView? last = Surface.View;

        hold.SetResult();

        Host.IsOpen.ShouldBeFalse();
        Surface.View.ShouldBeSameAs(last);
        Logged("restore now: done").ShouldBeTrue();
    }
}

using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Pause;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>The rarer paths of the opening (REF2c): the wait through the administrator task, a pause that is cancelled,
/// refused or late, and what the line of the opening says then.</summary>
public sealed class OverlayOpeningTests : OverlayHostTest
{
    private const string Slow = "Overlay.Note.NotPausedSlow";
    private const string Failed = "Overlay.Note.NotPausedFailed";

    [Fact]
    public void A_game_only_the_task_can_freeze_is_waited_for_until_1_5_s()
    {
        OpenThroughTheTask();

        Clock.Advance(TimeSpan.FromMilliseconds(1499));
        Desktop.Surface.ShouldBeNull();
        Host.IsOpen.ShouldBeTrue();
        Clock.Advance(TimeSpan.FromMilliseconds(1));

        Surface.View!.Note.ShouldBe(Slow);
        Clock.Advance(TimeSpan.FromMilliseconds(300));
    }

    [Fact]
    public void A_task_that_answers_in_the_second_wait_opens_at_once_without_the_note()
    {
        TaskCompletionSource hold = OpenThroughTheTask();
        Clock.Advance(TimeSpan.FromMilliseconds(800));
        Desktop.Surface.ShouldBeNull();

        hold.SetResult();

        Surface.View!.Note.ShouldBeNull();
        Surface.View.GameFrozen.ShouldBeTrue();
        Clock.Advance(TimeSpan.FromMilliseconds(300));
        Logged("freeze-ms=800; freeze-before-show=yes").ShouldBeTrue();
    }

    [Theory]
    [InlineData("gone")]
    [InlineData("not saved")]
    [InlineData("previous still paused")]
    public void A_game_that_was_not_frozen_opens_with_the_note(string why)
    {
        Start();
        switch (why)
        {
            case "gone":
                Services.Pauser.FreezeResult = ProcessPauseResult.Gone;
                break;
            case "not saved":
                Services.PausedStore.Hold = new TaskCompletionSource();
                Services.PausedStore.Hold.SetException(new IOException("full"));
                break;
            default:
                Host.Open();
                Step();
                Services.Pauser.UnfreezeResult = ProcessPauseResult.Failed;
                Host.Close();
                Host.IsOpen.ShouldBeFalse();
                Services.Lines.Entries.Clear();
                break;
        }

        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(300));

        Surface.View!.Note.ShouldBe(Failed);
        Logged("freeze-before-show=failed").ShouldBeTrue();
    }

    [Fact]
    public void An_administrator_game_without_the_permission_opens_with_the_note_that_says_so()
    {
        Start();
        Env.FocusElevated(Game);
        Services.AdminTask.Status = ElevatedCloseStatus.NotAllowed;

        Host.Open();

        Journal.ShouldContain("surface:reveal");
        Surface.View!.Note.ShouldBe("Overlay.Note.NotPausedElevated");
    }

    [Fact]
    public void The_note_of_a_failed_pause_does_not_come_back_in_the_next_opening()
    {
        Start();
        Services.Pauser.FreezeResult = ProcessPauseResult.Failed;
        Host.Open();
        Step();
        Surface.View!.Note.ShouldBe(Failed);
        Host.Close();
        Services.Pauser.FreezeResult = ProcessPauseResult.Done;

        Host.Open();

        Surface.View!.Note.ShouldBeNull();
        Surface.View.GameFrozen.ShouldBeTrue();
    }

    [Fact]
    public void A_late_pause_that_fails_keeps_the_note()
    {
        TaskCompletionSource hold = OpenWithALatePause();
        Services.Pauser.FreezeResult = ProcessPauseResult.Failed;

        hold.SetResult();

        Surface.View!.Note.ShouldBe(Slow);
    }

    [Fact]
    public void A_late_pause_takes_away_only_its_own_note()
    {
        TaskCompletionSource hold = OpenWithALatePause();
        Choose(OverlayItem.Restore);
        Press(GamepadButtons.A);
        Surface.View!.Note.ShouldBe("Overlay.Restored");

        hold.SetResult();

        Surface.View!.Note.ShouldBe("Overlay.Restored");
        Surface.View.GameFrozen.ShouldBeTrue();
    }

    [Fact]
    public void A_pause_cancelled_before_the_window_shows_ends_the_opening_and_the_next_one_works()
    {
        Start();
        TaskCompletionSource hold = Services.PausedStore.Hold = new TaskCompletionSource();
        Host.Open();

        hold.SetCanceled(TestContext.Current.CancellationToken);

        Host.IsOpen.ShouldBeFalse();
        Desktop.Surface.ShouldBeNull();
        Warned("could not open after the pause:").ShouldBeTrue();

        Services.PausedStore.Hold = null;
        Host.Open();
        Surface.View!.GameFrozen.ShouldBeTrue();
    }

    [Fact]
    public void One_run_of_the_task_that_is_cancelled_still_shows_the_window_with_the_note()
    {
        Start();
        Env.FocusElevated(Game);
        TaskCompletionSource hold = Services.AdminTask.Hold = new TaskCompletionSource();
        Host.Open();
        Journal.ShouldNotContain("surface:reveal");

        hold.SetCanceled(TestContext.Current.CancellationToken);

        Journal.ShouldContain("surface:reveal");
        Surface.View!.Note.ShouldBe(Failed);
        Warned("could not wait for the pause:").ShouldBeTrue();
    }

    [Fact]
    public void An_error_after_the_window_showed_leaves_the_overlay_open_and_the_game_frozen()
    {
        Start();
        Desktop.NameError = new InvalidOperationException("broken");

        Host.Open();

        Warned("could not open after the pause: broken").ShouldBeTrue();
        Host.IsOpen.ShouldBeTrue();
        Services.Pause.IsPaused.ShouldBeTrue();
        Journal.ShouldNotContain("unfreeze:200");
    }

    [Fact]
    public void A_refused_picture_of_the_game_goes_to_the_log_and_the_window_shows_without_it()
    {
        Start();
        Desktop.PictureWorks = false;

        Host.Open();

        Desktop.Cover.ShouldBeNull();
        Journal.ShouldContain("surface:open:focus");
        Warned("could not take the picture of the frozen game").ShouldBeTrue();
    }

    [Fact]
    public void The_refusal_of_the_focus_names_who_was_in_front_after_the_game_froze()
    {
        Start();
        TaskCompletionSource hold = Services.PausedStore.Hold = new TaskCompletionSource();
        Desktop.Refused.Add(FakeOverlayDesktop.OverlayHandle);
        Host.Open();
        Desktop.ForegroundProcessId = Other.Id;

        hold.SetResult();

        Logged("focus refused: in front before the window: 'chrome'").ShouldBeTrue();
        Clock.Advance(TimeSpan.FromMilliseconds(300));
        Logged("before='Charlie'").ShouldBeTrue();
    }

    [Fact]
    public void The_report_says_who_stayed_in_front()
    {
        Start(takeFocus: false);

        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(300));

        Logged("100ms='Charlie'; 300ms='Charlie'; got-front=no").ShouldBeTrue();
    }

    [Fact]
    public void The_report_says_the_overlay_closed_before_the_second_look()
    {
        Start();
        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(100));

        Host.Close();
        Clock.Advance(TimeSpan.FromMilliseconds(200));

        Logged("100ms=overlay; 300ms=closed; got-front=unknown").ShouldBeTrue();
    }

    [Theory]
    [InlineData(ElevatedCloseReason.Done, "taken-with-freeze")]
    [InlineData(ElevatedCloseReason.FrozenNotInFront, "asked-with-freeze")]
    public void The_report_says_if_the_one_run_of_the_task_got_the_front(ElevatedCloseReason answer, string word)
    {
        Start();
        Env.FocusElevated(Game);
        Services.AdminTask.OneRunAnswer = answer;

        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(300));

        Logged("open report: focus=" + word + ";").ShouldBeTrue();
    }

    /// <summary>Windows refuses to freeze the game directly, and the task has not answered yet.</summary>
    private TaskCompletionSource OpenThroughTheTask()
    {
        Start();
        Services.Pauser.FreezeResult = ProcessPauseResult.Denied;
        TaskCompletionSource hold = Services.AdminTask.Hold = new TaskCompletionSource();
        Host.Open();
        Journal.ShouldContain("task:Suspend:200");
        return hold;
    }

    /// <summary>The window is on screen with the note, and the game is still being frozen.</summary>
    private TaskCompletionSource OpenWithALatePause()
    {
        Start();
        TaskCompletionSource hold = Services.PausedStore.Hold = new TaskCompletionSource();
        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(300));
        Surface.View!.Note.ShouldBe(Slow);
        return hold;
    }
}

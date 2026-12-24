using Shouldly;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Pause;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>REF4: Windows may take a request for the front and switch only a moment later. The overlay waits for that without
/// holding its thread, so the window is drawn and hears the controller meanwhile; only what depends on the answer comes after.</summary>
public sealed class OverlayLateFocusTests : OverlayHostTest
{
    private const int OverlayWindow = FakeOverlayDesktop.OverlayHandle;

    [Fact]
    public void The_window_is_drawn_and_hears_the_controller_before_Windows_switches()
    {
        TaskCompletionSource late = OpenWithALateSwitch();

        Surface.View.ShouldNotBeNull();
        Logged("open steps:").ShouldBeTrue();
        Step();
        OverlayItem? first = Surface.Model!.Selected;
        Press(GamepadButtons.DPadDown);
        Surface.Model.Selected.ShouldNotBe(first);
        Logged("took the focus").ShouldBeFalse();

        late.SetResult();

        Logged("took the focus (a moment after the request)").ShouldBeTrue();
    }

    [Fact]
    public void The_line_of_the_opening_says_how_it_ended()
    {
        TaskCompletionSource late = OpenWithALateSwitch();
        Clock.Advance(TimeSpan.FromMilliseconds(250));

        late.SetResult();
        Clock.Advance(TimeSpan.FromMilliseconds(300));

        Logged("open report: focus=delayed; before='Charlie'; 100ms=overlay; 300ms=overlay; got-front=yes; pause=Paused").ShouldBeTrue();
    }

    [Fact]
    public void The_note_of_a_failed_pause_does_not_wait_for_the_answer()
    {
        Start();
        Services.Pauser.FreezeResult = ProcessPauseResult.Failed;

        TaskCompletionSource late = OpenStartedWithALateSwitch();

        Surface.View!.Note.ShouldBe("Overlay.Note.NotPausedFailed");
        late.SetResult();
        Surface.View.Note.ShouldBe("Overlay.Note.NotPausedFailed");
    }

    [Fact]
    public void An_answer_that_comes_late_does_not_cover_what_an_action_said_meanwhile()
    {
        Start();
        Services.Pauser.FreezeResult = ProcessPauseResult.Failed;
        TaskCompletionSource late = OpenStartedWithALateSwitch();
        Step();
        Choose(OverlayItem.Restore);
        Press(GamepadButtons.A);
        Surface.View!.Note.ShouldBe("Overlay.Restored");

        late.SetResult();

        Surface.View!.Note.ShouldBe("Overlay.Restored");
    }

    [Fact]
    public void The_looks_that_confirm_the_focus_come_after_the_answer()
    {
        TaskCompletionSource late = OpenWithALateSwitch();
        Journal.Clear();

        Clock.Advance(TimeSpan.FromMilliseconds(300));
        Journal.ShouldBeEmpty("the first request is still being answered");

        late.SetResult();
        Clock.Advance(TimeSpan.FromMilliseconds(300));
        Logged("focus-confirm: 100 ms=ok; 300 ms=ok").ShouldBeTrue();
    }

    [Fact]
    public void A_refusal_is_told_when_it_comes_and_the_looks_ask_again()
    {
        Desktop.Refused.Add(OverlayWindow);
        TaskCompletionSource late = OpenWithALateSwitch();
        Logged("opened without the focus").ShouldBeFalse();

        late.SetResult();
        Logged("opened without the focus: Windows kept the game in front").ShouldBeTrue();

        Clock.Advance(TimeSpan.FromMilliseconds(300));
        Logged("focus-confirm: 100 ms=refused; 300 ms=refused").ShouldBeTrue();
        Logged("open report: focus=refused;").ShouldBeTrue();
    }

    [Fact]
    public void An_administrator_window_that_shows_up_meanwhile_is_asked_through_the_task()
    {
        Desktop.Refused.Add(OverlayWindow);
        TaskCompletionSource late = OpenWithALateSwitch();
        Env.FocusElevated(Other);

        late.SetResult();

        Journal[^1].ShouldBe("task:Focus:777");
    }

    [Fact]
    public void Closed_before_the_answer_nothing_more_is_said_or_asked()
    {
        Desktop.Refused.Add(OverlayWindow);
        TaskCompletionSource late = OpenWithALateSwitch();
        Press(GamepadButtons.B);
        Host.IsOpen.ShouldBeFalse();
        Env.FocusElevated(Other);
        Journal.Clear();

        late.SetResult();
        Clock.Advance(TimeSpan.FromSeconds(1));

        Journal.ShouldBeEmpty();
        Logged("opened without the focus").ShouldBeFalse();
        Logged("open report: focus=closed; before='Charlie'; 100ms=closed; 300ms=closed; got-front=unknown").ShouldBeTrue();
    }

    [Fact]
    public void Taking_the_front_back_does_not_hold_the_window_either()
    {
        TaskCompletionSource late = OpenAndLoseTheFront();
        Journal.ShouldBe(["read:game-front", "focus:overlay"]);

        OverlayItem? first = Surface.Model!.Selected;
        Press(GamepadButtons.DPadDown);
        Surface.Model.Selected.ShouldNotBe(first);
        Logged("took the front back").ShouldBeFalse();

        late.SetResult();

        Logged("took the front back at 100 ms (first request)").ShouldBeTrue();
    }

    [Fact]
    public void Closed_while_it_takes_the_front_back_nothing_is_said()
    {
        TaskCompletionSource late = OpenAndLoseTheFront();
        Desktop.Refused.Add(OverlayWindow);
        Press(GamepadButtons.B);

        late.SetResult();
        Clock.Advance(TimeSpan.FromSeconds(1));

        Logged("Windows did not give the front back").ShouldBeFalse();
        Logged("focus-confirm").ShouldBeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_answer_that_comes_in_the_next_opening_says_nothing_there(bool toTheOpening)
    {
        TaskCompletionSource late = toTheOpening ? OpenWithALateSwitch() : OpenAndLoseTheFront();
        Host.Close();
        Host.Open();
        Services.Lines.Entries.Clear();

        late.SetResult();

        Services.Lines.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void A_chosen_window_that_comes_late_closes_the_overlay_only_then()
    {
        TaskCompletionSource late = ChooseAWindowThatComesLate();

        // The buttons are left out meanwhile, as in any action, and the overlay is alive.
        Press(GamepadButtons.B);
        Journal.ShouldBe(["restore:3000", "focus:3000"]);
        Surface.Model!.Screen.ShouldBe(OverlayScreen.Windows);

        late.SetResult();

        Journal.ShouldBe(["restore:3000", "focus:3000", "surface:close"]);
        Host.IsOpen.ShouldBeFalse();
        Logged("the game stays paused while 'chrome' is in front").ShouldBeTrue();
        Services.Pause.IsPaused.ShouldBeTrue();
    }

    [Fact]
    public void A_chosen_window_that_Windows_refuses_late_leaves_the_overlay_open_with_the_note()
    {
        Desktop.Refused.Add(OtherWindow);
        TaskCompletionSource late = ChooseAWindowThatComesLate();

        late.SetResult();

        Surface.View!.Note.ShouldBe("Overlay.Windows.FocusRefused");
        Surface.View.Busy.ShouldBeFalse();
        Press(GamepadButtons.B);
        Surface.Model!.Screen.ShouldBe(OverlayScreen.Home);
    }

    [Fact]
    public void While_the_chosen_window_comes_the_overlay_does_not_take_the_front_back()
    {
        TaskCompletionSource late = ChooseAWindowThatComesLate();

        // Windows switched and the overlay did not see it yet: the look of 300 ms after the opening falls right here.
        Desktop.Foreground = OtherWindow;
        Clock.Advance(TimeSpan.FromMilliseconds(200));
        Journal.ShouldBe(["restore:3000", "focus:3000"]);

        late.SetResult();
        Clock.Advance(TimeSpan.FromMilliseconds(300));

        Host.IsOpen.ShouldBeFalse();
        Journal.ShouldBe(["restore:3000", "focus:3000", "surface:close"]);
        Desktop.Foreground.ShouldBe((nint)OtherWindow);
    }

    [Fact]
    public void While_the_chosen_window_comes_the_administrator_task_is_not_asked_either()
    {
        Desktop.Refused.Add(OverlayWindow);
        TaskCompletionSource opening = OpenWithALateSwitch();
        Show(Other, OtherWindow);
        Step();
        GoTo(OverlayScreen.Windows);
        Desktop.LateSwitch = new();
        Press(GamepadButtons.A);
        Journal[^1].ShouldBe("focus:3000");
        Env.FocusElevated(Other);

        opening.SetResult();

        Logged("opened without the focus").ShouldBeTrue();
        Journal.ShouldNotContain("task:Focus:777");
    }

    [Fact]
    public void After_a_refusal_the_look_goes_on_and_the_overlay_takes_the_front_back()
    {
        Desktop.Refused.Add(OtherWindow);
        TaskCompletionSource late = ChooseAWindowThatComesLate();
        Desktop.Foreground = GameWindow;
        Clock.Advance(TimeSpan.FromMilliseconds(200));
        Journal.ShouldBe(["restore:3000", "focus:3000"]);

        late.SetResult();
        Clock.Advance(TimeSpan.FromMilliseconds(100));

        Journal.ShouldBe(["restore:3000", "focus:3000", "read:game-front", "focus:overlay"]);
        Logged("focus-confirm: 100 ms=ok; 300 ms=retaken").ShouldBeTrue();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_overlay_closed_before_the_chosen_window_comes_leaves_no_game_paused(bool comes)
    {
        if (!comes)
        {
            Desktop.Refused.Add(OtherWindow);
        }

        TaskCompletionSource late = ChooseAWindowThatComesLate();
        Host.Close();
        Host.IsOpen.ShouldBeFalse();
        Journal.Clear();

        late.SetResult();

        Journal.ShouldBeEmpty();
        Services.Pause.IsPaused.ShouldBeFalse();
        Logged("the game stays paused").ShouldBeFalse();
        Logged("the overlay stays open").ShouldBeFalse();
    }

    [Fact]
    public void A_window_chosen_in_an_earlier_opening_does_not_touch_the_next_one()
    {
        TaskCompletionSource late = ChooseAWindowThatComesLate();
        Host.Close();
        Host.Open();
        Step();

        // The new opening looks after its own front, without waiting for the old choice.
        Desktop.Foreground = GameWindow;
        Journal.Clear();
        Clock.Advance(TimeSpan.FromMilliseconds(100));
        Journal.ShouldContain("focus:overlay");

        late.SetResult();

        Host.IsOpen.ShouldBeTrue();
        Services.Pause.IsPaused.ShouldBeTrue();
        Logged("the game stays paused").ShouldBeFalse();
        Press(GamepadButtons.B);
        Host.IsOpen.ShouldBeFalse();
    }

    /// <summary>Opens over the game; Windows takes the request and has not switched yet.</summary>
    private TaskCompletionSource OpenWithALateSwitch()
    {
        Start();
        return OpenStartedWithALateSwitch();
    }

    private TaskCompletionSource OpenStartedWithALateSwitch()
    {
        Desktop.Answer = FocusOutcome.Delayed;
        TaskCompletionSource late = Desktop.LateSwitch = new();
        Host.Open();
        Journal.ShouldContain("focus:overlay");
        return late;
    }

    /// <summary>Another program takes the front right after the overlay opened, and Windows is slow to give it back.</summary>
    private TaskCompletionSource OpenAndLoseTheFront()
    {
        Start();
        Host.Open();
        Step();
        Desktop.Foreground = GameWindow;
        TaskCompletionSource late = Desktop.LateSwitch = new();
        Journal.Clear();
        Clock.Advance(TimeSpan.FromMilliseconds(100));
        return late;
    }

    private TaskCompletionSource ChooseAWindowThatComesLate()
    {
        OpenReady();
        Show(Other, OtherWindow);
        GoTo(OverlayScreen.Windows);
        TaskCompletionSource late = Desktop.LateSwitch = new();
        Journal.Clear();
        Press(GamepadButtons.A);
        return late;
    }
}

using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>What the log says about how Windows gave the focus (REF1): the lines the tablet test and the diagnosis of
/// the focus read, on the way in and on the way out.</summary>
public sealed class OverlayFocusOutcomeTests : OverlayHostTest
{
    [Theory]
    [InlineData(FocusOutcome.AlreadyInFront, "already-in-front", "it was already in front")]
    [InlineData(FocusOutcome.Direct, "direct", "first request")]
    [InlineData(FocusOutcome.AfterInput, "after-input", "after an unassigned key press")]
    [InlineData(FocusOutcome.AttachedInput, "attached-input", "after joining the input of the window in front")]
    [InlineData(FocusOutcome.Delayed, "delayed", "a moment after the request")]
    public void The_log_tells_how_the_focus_came_and_went(FocusOutcome outcome, string token, string text)
    {
        Desktop.Answer = outcome;
        Start();

        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(500));

        Logged("took the focus (" + text + ")").ShouldBeTrue();
        Logged("focus=" + token).ShouldBeTrue();

        Step();
        Press(GamepadButtons.B);
        Logged("gave the focus back to the game (" + text + ")").ShouldBeTrue();
    }

    [Fact]
    public void Windows_keeping_the_focus_on_the_way_out_is_only_logged()
    {
        OpenReady();
        Desktop.Refused.Add(GameWindow);

        Press(GamepadButtons.B);

        Host.IsOpen.ShouldBeFalse();
        Logged("Windows did not give the focus back to the window that had it").ShouldBeTrue();
    }

    [Fact]
    public void Without_taking_the_focus_closing_gives_nothing_back()
    {
        OpenReady(takeFocus: false);

        Press(GamepadButtons.B);

        Journal.ShouldBe(["surface:close", "unfreeze:200"]);
    }

    [Fact]
    public void Closing_twice_or_with_the_overlay_closed_does_nothing_more()
    {
        Start();
        Host.Close();
        Journal.ShouldBeEmpty();

        Host.Open();
        Step();
        Host.Close();
        Journal.Clear();

        Host.Close();

        Journal.ShouldBeEmpty();
        Host.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void An_error_nobody_expected_while_confirming_the_focus_goes_to_the_log_and_the_overlay_stays()
    {
        Start();
        Host.Open();
        Desktop.Foreground = OtherWindow;
        Desktop.OnFocus = () => throw new InvalidOperationException("broken");

        Clock.Advance(TimeSpan.FromMilliseconds(100));

        Warned("could not confirm the focus: broken").ShouldBeTrue();
        Host.IsOpen.ShouldBeTrue();
    }

    [Fact]
    public void An_administrator_window_over_a_game_kept_frozen_goes_straight_to_the_task()
    {
        OpenReady();
        Show(Other, OtherWindow);
        GoTo(OverlayScreen.Windows);
        Press(GamepadButtons.A);
        Env.FocusElevated(Other);
        Journal.Clear();

        Host.Open();

        Journal.ShouldBe(["read:game-front", "surface:open:focus", "read:game-front", "task:Focus:777"]);
        Logged("opened without the focus: the program in front runs as administrator").ShouldBeTrue();
    }

    [Fact]
    public void An_administrator_window_that_shows_up_while_the_game_freezes_is_asked_through_the_task()
    {
        Start();
        Desktop.Refused.Add(FakeOverlayDesktop.OverlayHandle);
        Desktop.OnFocus = () => Env.FocusElevated(Other);

        Host.Open();

        Journal[^1].ShouldBe("task:Focus:777");
        Logged("focus refused: in front before the window: 'Charlie'").ShouldBeTrue();
    }

    [Fact]
    public void An_error_nobody_expected_in_the_task_leaves_the_overlay_open_without_the_front()
    {
        Start();
        Services.AdminTask.FocusError = new InvalidOperationException("broken");
        Desktop.Refused.Add(FakeOverlayDesktop.OverlayHandle);
        Desktop.OnFocus = () => Env.FocusElevated(Other);

        Host.Open();

        Host.IsOpen.ShouldBeTrue();
        Warned("could not ask the administrator task for the front: broken").ShouldBeTrue();
    }

    [Fact]
    public void An_error_reading_who_is_in_front_only_costs_the_lines_of_the_log()
    {
        OpenReady();
        GoTo(OverlayScreen.Profiles);
        Desktop.NameError = new InvalidOperationException("broken");

        Press(GamepadButtons.A);
        Clock.Advance(TimeSpan.FromSeconds(7));

        Warned("could not write the open report: broken").ShouldBeTrue();
        Warned("could not trace the program in front: broken").ShouldBeTrue();
        Warned("could not read the program in front: broken").ShouldBeTrue();
        Surface.View!.Note.ShouldBe("Overlay.Applied");
        Press(GamepadButtons.B);
        Press(GamepadButtons.B);
        Host.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void Over_an_administrator_window_the_report_says_the_task_was_asked_and_the_log_follows_who_is_in_front()
    {
        OpenOverAnAdministratorWindow(inFront: OtherWindow);

        Clock.Advance(TimeSpan.FromMilliseconds(5950));
        Desktop.ForegroundProcessId = Other.Id;
        Clock.Advance(TimeSpan.FromSeconds(1));

        Logged("open report: focus=refused-asked-task").ShouldBeTrue();
        Logged("front trace after the focus was refused: 0 ms 'Charlie'; 6000 ms 'chrome'").ShouldBeTrue();
    }

    [Fact]
    public void An_overlay_that_Windows_already_put_in_front_of_an_administrator_window_does_not_ask_the_task()
    {
        Desktop.Answer = FocusOutcome.AlreadyInFront;

        OpenOverAnAdministratorWindow(inFront: FakeOverlayDesktop.OverlayHandle);

        Journal.ShouldBe(["read:game-front", "surface:open:focus", "focus:overlay"]);
        Logged("took the focus (it was already in front)").ShouldBeTrue();
    }

    [Fact]
    public void Without_taking_the_focus_an_administrator_game_is_only_frozen()
    {
        Start(takeFocus: false);
        Env.FocusElevated(Game);

        Host.Open();
        Clock.Advance(TimeSpan.FromSeconds(1));

        Journal.ShouldContain("task:Suspend:200");
        Journal.ShouldContain("surface:open:nofocus");
        Journal.ShouldNotContain(line => line.Contains("Focus", StringComparison.Ordinal));
    }

    /// <summary>The overlay opens over an administrator window, with the game kept frozen behind it.</summary>
    /// <param name="inFront">The window in front once the overlay's own window is on screen.</param>
    private void OpenOverAnAdministratorWindow(nint inFront)
    {
        OpenReady();
        Show(Other, OtherWindow);
        GoTo(OverlayScreen.Windows);
        Press(GamepadButtons.A);
        Env.FocusElevated(Other);
        Desktop.Foreground = inFront;
        Journal.Clear();
        Host.Open();
    }
}

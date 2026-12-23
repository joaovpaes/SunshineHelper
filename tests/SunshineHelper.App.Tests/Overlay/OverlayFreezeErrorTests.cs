using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Pause;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>Errors nobody expected around the frozen game (REF1): the overlay goes on, the log says it, and the game
/// is not left frozen when the app can still help it (P2).</summary>
public sealed class OverlayFreezeErrorTests : OverlayHostTest
{
    private static InvalidOperationException Broken => new("broken");

    [Fact]
    public void An_error_while_freezing_opens_the_overlay_with_the_note()
    {
        Start();
        Services.Pauser.Error = Broken;

        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(500));

        Host.IsOpen.ShouldBeTrue();
        Surface.View!.Note.ShouldBe("Overlay.Note.NotPausedFailed");
        Warned("failed: broken").ShouldBeTrue();
        Logged("pause=error").ShouldBeTrue();
        Journal.ShouldNotContain("picture");
    }

    [Fact]
    public void A_window_that_cannot_be_made_lets_the_game_run_again()
    {
        Start();
        Desktop.SurfaceError = Broken;

        Host.Open();

        Host.IsOpen.ShouldBeFalse();
        Journal.ShouldContain("freeze:200");
        Journal[^1].ShouldBe("unfreeze:200");
        Services.Pause.IsPaused.ShouldBeFalse();
        Warned("could not open after the pause: broken").ShouldBeTrue();

        Desktop.SurfaceError = null;
        Host.Open();
        Host.IsOpen.ShouldBeTrue();
    }

    [Fact]
    public void An_error_while_letting_the_game_run_still_closes_and_gives_the_focus_back()
    {
        OpenReady();
        Services.Pauser.Error = Broken;

        Press(GamepadButtons.B);

        Host.IsOpen.ShouldBeFalse();
        Journal.ShouldBe(["surface:close", "unfreeze:200", "focus:2000"]);
        Warned("resume failed: broken").ShouldBeTrue();
    }

    [Fact]
    public void An_error_at_the_10_minute_limit_keeps_the_overlay_open()
    {
        OpenReady();
        Services.Pauser.Error = Broken;

        Clock.Advance(GamePauseService.MaxPause);
        Frame.Fire();

        Host.IsOpen.ShouldBeTrue();
        Warned("resume failed: broken").ShouldBeTrue();
        Host.Probe.Note.ShouldBeNull();
    }

    [Fact]
    public void An_error_with_the_game_kept_frozen_behind_another_window_is_tried_again_the_next_second()
    {
        OpenReady();
        Show(Other, OtherWindow);
        GoTo(OverlayScreen.Windows);
        Press(GamepadButtons.A);
        Desktop.ForegroundProcessId = Game.Id;
        Services.Pauser.Error = Broken;

        HoldTimer.Fire();

        Warned("could not check the game kept paused: broken").ShouldBeTrue();
        HoldTimer.Running.ShouldBeTrue();

        Services.Pauser.Error = null;
        HoldTimer.Fire();
        Services.Pause.IsPaused.ShouldBeFalse();
        HoldTimer.Running.ShouldBeFalse();
    }

    [Fact]
    public void Opening_over_a_game_kept_frozen_does_not_freeze_what_is_in_front_now()
    {
        OpenReady();
        Show(Other, OtherWindow);
        GoTo(OverlayScreen.Windows);
        Press(GamepadButtons.A);
        Journal.Clear();

        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(500));

        Journal.ShouldNotContain(line => line.StartsWith("freeze:", StringComparison.Ordinal));
        Journal.ShouldContain("surface:open:focus");
        Services.Pause.IsPaused.ShouldBeTrue();
        Logged("pause=kept-from-before").ShouldBeTrue();
    }

    [Fact]
    public async Task A_game_somebody_else_let_run_is_not_watched_any_more()
    {
        OpenReady();
        Show(Other, OtherWindow);
        GoTo(OverlayScreen.Windows);
        Press(GamepadButtons.A);
        HoldTimer.Running.ShouldBeTrue();
        await Services.Pause.ResumeAsync("the stream ended", TestContext.Current.CancellationToken);
        Journal.Clear();

        HoldTimer.Fire();

        HoldTimer.Running.ShouldBeFalse();
        Journal.ShouldBeEmpty();
    }
}

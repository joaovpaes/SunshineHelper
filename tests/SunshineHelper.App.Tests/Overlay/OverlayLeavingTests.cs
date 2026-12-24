using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Pause;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>What closes the overlay and only then does its work (REF2g): what happens from the A that confirmed to the
/// work itself, and what is said about it.</summary>
public sealed class OverlayLeavingTests : OverlayHostTest
{
    private void OpenHome()
    {
        Start();
        Services.CanEnd = true;
        Services.Playnite.Record(@"D:\Games\Charlie");
        Services.Playnite.Search.InFolder.Add(new FoundProcess(Game, GameWindow, Elevated: false));
        Services.GameNames.Remember(Game.Name, "Delta");
        Host.Open();
        Step();
        Journal.Clear();
        Env.Calls.Clear();
    }

    private bool WorkBegan => Journal.Contains("app:end-session") || Env.Calls.Exists(call => call.StartsWith("closeWindow", StringComparison.Ordinal));

    [Theory]
    [InlineData(OverlayItem.CloseGame)]
    [InlineData(OverlayItem.EndSession)]
    public void While_the_A_that_confirmed_is_down_the_other_buttons_do_nothing(OverlayItem item)
    {
        OpenHome();
        Choose(item);
        Services.Gamepad.Held = GamepadButtons.A;
        Step();

        Services.Gamepad.Held = GamepadButtons.A | GamepadButtons.RightShoulder;
        Step();

        Surface.Model!.Screen.ShouldBe(OverlayScreen.Home);
        WorkBegan.ShouldBeFalse();
    }

    [Theory]
    [InlineData(OverlayItem.CloseGame)]
    [InlineData(OverlayItem.EndSession)]
    public void The_game_stays_still_until_the_window_is_gone_and_only_then_the_work_begins(OverlayItem item)
    {
        // D-OVERLAY-FECHAR-TRAVA: a game that ran under the way out, with the curtain coming in, left it at 30 frames per second.
        OpenHome();
        Choose(item);
        Journal.Clear();
        TaskCompletionSource wayOut = Leaving();

        Press(GamepadButtons.A);
        Clock.Advance(TimeSpan.FromMilliseconds(600));
        Journal.ShouldBe(["surface:close"]);
        Services.Pause.IsPaused.ShouldBeTrue();
        Host.IsOpen.ShouldBeTrue();
        WorkBegan.ShouldBeFalse();

        wayOut.SetResult();

        Host.IsOpen.ShouldBeFalse();
        Journal[1].ShouldBe("unfreeze:200");
        WorkBegan.ShouldBeTrue();
        Journal.ShouldNotContain("focus:2000");
    }

    [Theory]
    [InlineData(OverlayItem.CloseGame)]
    [InlineData(OverlayItem.EndSession)]
    public void A_button_that_goes_down_during_the_way_out_is_not_read_by_the_game(OverlayItem item)
    {
        OpenHome();
        Choose(item);
        Journal.Clear();
        TaskCompletionSource wayOut = Leaving();
        Press(GamepadButtons.A);

        Services.Gamepad.Held = GamepadButtons.B;
        wayOut.SetResult();
        Clock.Advance(TimeSpan.FromMilliseconds(100));
        Journal.ShouldBe(["surface:close"]);

        Services.Gamepad.Held = GamepadButtons.None;
        Clock.Advance(TimeSpan.FromMilliseconds(100));

        Journal[1].ShouldBe("unfreeze:200");
        WorkBegan.ShouldBeTrue();
    }

    /// <summary>P2: the game never waits for a window that does not go away.</summary>
    [Theory]
    [InlineData(OverlayItem.CloseGame)]
    [InlineData(OverlayItem.EndSession)]
    public void A_way_out_that_does_not_end_holds_the_game_for_two_seconds_at_most(OverlayItem item)
    {
        OpenHome();
        Choose(item);
        Leaving();
        Press(GamepadButtons.A);

        Clock.Advance(TimeSpan.FromMilliseconds(1900));
        Services.Pause.IsPaused.ShouldBeTrue();
        Clock.Advance(TimeSpan.FromMilliseconds(200));

        Services.Pause.IsPaused.ShouldBeFalse();
        Host.IsOpen.ShouldBeFalse();
        WorkBegan.ShouldBeTrue();
        Warned("the window was still there 2 s after closing").ShouldBeTrue();
    }

    [Fact]
    public void Going_back_to_the_game_does_not_wait_for_the_way_out()
    {
        OpenHome();
        Leaving();

        Press(GamepadButtons.B);

        Journal.ShouldBe(["surface:close", "unfreeze:200", "focus:2000"]);
        Host.IsOpen.ShouldBeFalse();
    }

    /// <summary>The window takes its time to leave, as on the screen; the test says when it is gone.</summary>
    private TaskCompletionSource Leaving() => Surface.WayOut = new TaskCompletionSource();

    [Fact]
    public void Closing_the_game_says_its_name_in_Playnite_and_the_result_goes_to_the_log()
    {
        OpenHome();
        Env.ClosesPolitely.Add(Game.Id);

        Choose(OverlayItem.CloseGame);
        Press(GamepadButtons.A);

        CloseGameAlertView alert = Services.CloseGameAlert!.Snapshot();
        alert.Result.ShouldBe(CloseGameResult.Closed);
        alert.GameName.ShouldBe("Delta");
        Logged("close the game: Closed").ShouldBeTrue();
    }

    [Fact]
    public void A_game_that_leaves_late_is_also_called_by_its_name_in_Playnite()
    {
        OpenHome();
        Choose(OverlayItem.CloseGame);
        Env.LeavesSlowly.Add(Game.Id);

        Press(GamepadButtons.A);

        CloseGameAlertView alert = Services.CloseGameAlert!.Snapshot();
        alert.Result.ShouldBe(CloseGameResult.Closed);
        alert.GameName.ShouldBe("Delta");
        Logged("close the game: AwaitingConfirmation").ShouldBeTrue();
    }

    [Fact]
    public void Ending_the_session_says_the_name_in_Playnite_of_the_game_still_open_and_the_result_goes_to_the_log()
    {
        OpenHome();
        Services.EndResult = new EndSessionOutcome(EndSessionResult.GameStillOpen, Game.Name);

        Choose(OverlayItem.EndSession);
        Press(GamepadButtons.A);

        Services.CloseGameAlert!.Snapshot().GameName.ShouldBe("Delta");
        Logged("end session: GameStillOpen").ShouldBeTrue();
    }

    [Fact]
    public void Without_the_close_game_service_the_log_says_nothing_was_closed()
    {
        OpenHome();
        Services.CloseGame = null;

        Choose(OverlayItem.CloseGame);
        Press(GamepadButtons.A);

        Warned("the close-game service is not available; nothing was closed").ShouldBeTrue();
    }
}

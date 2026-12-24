using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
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
    public void The_work_begins_only_with_the_overlay_closed_and_the_game_does_not_get_the_focus_back(OverlayItem item)
    {
        OpenHome();
        Choose(item);
        Journal.Clear();

        // Another button goes down just as the game runs again: closing waits for it too.
        Services.Pauser.OnUnfreeze = () => Services.Gamepad.Held = GamepadButtons.B;
        Press(GamepadButtons.A);
        Journal.ShouldBe(["unfreeze:200", "surface:close"]);
        Host.IsOpen.ShouldBeTrue();
        WorkBegan.ShouldBeFalse();

        Services.Gamepad.Held = GamepadButtons.None;
        Clock.Advance(TimeSpan.FromMilliseconds(100));

        Host.IsOpen.ShouldBeFalse();
        WorkBegan.ShouldBeTrue();
        Journal.ShouldNotContain("focus:2000");
    }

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

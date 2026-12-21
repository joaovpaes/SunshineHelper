using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Pause;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>"Close the game" on the overlay's home screen (E19c-2, addendum 10 of ADR 0016): behind the
/// release switch, always after a question; the game runs again, the overlay closes and the game is
/// asked to close; how it went is said by the alert of the close-game combo.</summary>
public sealed class OverlayCloseGameTests : OverlayHostTest
{
    /// <summary>Playnite reports the game (the one in front, <see cref="OverlayHostTest.Game"/>) and it has a window.</summary>
    private void PlayniteKnowsTheGame()
    {
        Services.Playnite.Record(@"D:\Games\Charlie");
        Services.Playnite.Search.InFolder.Add(new FoundProcess(Game, GameWindow, Elevated: false));
    }

    [Fact]
    public void With_the_switch_off_the_entry_says_soon()
    {
        Start();
        Host.Open();
        Step();

        Surface.Model!.IsAvailable(OverlayItem.CloseGame).ShouldBeFalse();
    }

    [Fact]
    public void A_only_opens_the_question_and_B_cancels_it_without_touching_the_game()
    {
        Start(closeGame: true);
        PlayniteKnowsTheGame();
        Host.Open();
        Step();
        Journal.Clear();

        Choose(OverlayItem.CloseGame);

        Surface.Model!.ConfirmingCloseGame.ShouldBeTrue();
        Host.IsOpen.ShouldBeTrue();
        Env.Calls.ShouldNotContain(call => call.StartsWith("closeWindow", StringComparison.Ordinal));

        Press(GamepadButtons.B);

        Surface.Model.ConfirmingCloseGame.ShouldBeFalse();
        Host.IsOpen.ShouldBeTrue();
        Env.Calls.ShouldNotContain(call => call.StartsWith("closeWindow", StringComparison.Ordinal));
    }

    [Fact]
    public void Confirming_lets_the_game_run_closes_the_overlay_and_asks_the_game_to_close()
    {
        Start(closeGame: true);
        PlayniteKnowsTheGame();
        Env.ClosesPolitely.Add(Game.Id);
        Host.Open();
        Step();
        Journal.Clear();

        Choose(OverlayItem.CloseGame);
        Press(GamepadButtons.A);

        Host.IsOpen.ShouldBeFalse();
        int unfreeze = Journal.IndexOf("unfreeze:200");
        unfreeze.ShouldBeGreaterThanOrEqualTo(0);
        Journal.IndexOf("surface:close").ShouldBeGreaterThan(unfreeze);
        Env.Calls.ShouldContain("closeWindow:200:2000");
        CloseGameAlertView alert = Services.CloseGameAlert!.Snapshot();
        alert.Kind.ShouldBe(CloseGameAlertKind.Result);
        alert.Result.ShouldBe(CloseGameResult.Closed);
        alert.FromOverlay.ShouldBeTrue();
    }

    [Fact]
    public void A_frame_250_ms_late_is_logged_once_every_5_seconds()
    {
        // D-OVERLAY-FECHAR-SEGUNDO-A: the second A got lost in a slow frame, and nothing in the log said so.
        Start(closeGame: true);
        Host.Open();
        Step();

        Clock.Advance(TimeSpan.FromMilliseconds(300));
        Frame.Fire();
        Clock.Advance(TimeSpan.FromMilliseconds(300));
        Frame.Fire();

        Services.Lines.Entries.Count(entry => entry.Message.Contains("slow frame: 300 ms since the last one", StringComparison.Ordinal)).ShouldBe(1);
    }

    [Fact]
    public void Closing_tells_the_frames_over_100_ms_by_screen()
    {
        // EV6: the tablet test sums these lines (tools/tablet_results.ps1).
        Start(closeGame: true);
        Host.Open();
        Step();
        Clock.Advance(TimeSpan.FromMilliseconds(150));
        Frame.Fire();
        Press(GamepadButtons.B);

        Host.IsOpen.ShouldBeFalse();
        // Two waits: the slow one, and the one up to B (it closes on the frame it went down).
        Logged("frames by screen (frames, over 100 ms, longest ms): Home 2 1 150").ShouldBeTrue();
    }

    [Fact]
    public void Frames_on_time_log_nothing()
    {
        Start(closeGame: true);
        Host.Open();
        for (int i = 0; i < 20; i++)
        {
            Step();
        }

        Logged("slow frame").ShouldBeFalse();
    }

    [Fact]
    public void A_game_that_does_not_close_says_so_and_choosing_again_ends_it()
    {
        Start(closeGame: true);
        PlayniteKnowsTheGame();
        Host.Open();
        Step();

        Choose(OverlayItem.CloseGame);
        Press(GamepadButtons.A);
        Services.CloseGameAlert!.Snapshot().Result.ShouldBe(CloseGameResult.AwaitingConfirmation);

        Host.Open();
        Step();
        Choose(OverlayItem.CloseGame);
        Press(GamepadButtons.A);

        Env.Calls.ShouldContain("killTree:200");
        Services.CloseGameAlert.Snapshot().Result.ShouldBe(CloseGameResult.Forced);
    }

    [Fact]
    public void Without_a_game_from_Playnite_the_alert_says_it_found_none_and_nothing_is_closed()
    {
        Start(closeGame: true);
        Host.Open();
        Step();

        Choose(OverlayItem.CloseGame);
        Press(GamepadButtons.A);

        Services.CloseGameAlert!.Snapshot().Result.ShouldBe(CloseGameResult.NoTarget);
        Env.Calls.ShouldNotContain(call => call.StartsWith("closeWindow", StringComparison.Ordinal));
    }
}

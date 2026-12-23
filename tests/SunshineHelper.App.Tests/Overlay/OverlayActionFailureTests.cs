using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Pause;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>"Close the game" and "End session" when the app itself fails (REF1): the alert never stays on screen
/// saying it is still working.</summary>
public sealed class OverlayActionFailureTests : OverlayHostTest
{
    private void OpenHome()
    {
        Start();
        Services.CanEnd = true;
        Services.Playnite.Record(@"D:\Games\Charlie");
        Services.Playnite.Search.InFolder.Add(new FoundProcess(Game, GameWindow, Elevated: false));
        Host.Open();
        Step();
    }

    [Fact]
    public void Without_the_close_game_service_the_overlay_stays_and_says_so()
    {
        OpenHome();
        Services.CloseGame = null;
        Journal.Clear();

        Choose(OverlayItem.CloseGame);
        Press(GamepadButtons.A);

        Host.IsOpen.ShouldBeTrue();
        Surface.View!.Note.ShouldBe("Overlay.CloseGame.Unavailable");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Warn);
        Journal.ShouldBeEmpty();
    }

    [Fact]
    public void An_error_nobody_expected_while_closing_the_game_takes_the_alert_away()
    {
        OpenHome();
        Choose(OverlayItem.CloseGame);
        SessionStore.ThrowOnRead = new InvalidOperationException("broken");

        Press(GamepadButtons.A);

        Host.IsOpen.ShouldBeFalse();
        Services.Pause.IsPaused.ShouldBeFalse();
        Services.CloseGameAlert!.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);
        Warned("close the game failed: broken").ShouldBeTrue();
    }

    [Fact]
    public void A_game_that_leaves_late_changes_the_alert()
    {
        OpenHome();
        Choose(OverlayItem.CloseGame);
        Env.LeavesSlowly.Add(Game.Id);

        Press(GamepadButtons.A);

        Services.CloseGameAlert!.Snapshot().Result.ShouldBe(CloseGameResult.Closed);
        Env.Calls.ShouldNotContain(call => call.StartsWith("kill", StringComparison.Ordinal));
    }

    [Fact]
    public void An_error_nobody_expected_while_ending_the_session_is_told_on_the_alert()
    {
        OpenHome();
        Services.EndError = new InvalidOperationException("broken");

        Choose(OverlayItem.EndSession);
        Press(GamepadButtons.A);

        CloseGameAlertView alert = Services.CloseGameAlert!.Snapshot();
        alert.Kind.ShouldBe(CloseGameAlertKind.EndSessionStopped);
        alert.EndSession.ShouldBe(EndSessionResult.PlayniteStillOpen);
        Warned("end session failed: InvalidOperationException").ShouldBeTrue();
    }
}

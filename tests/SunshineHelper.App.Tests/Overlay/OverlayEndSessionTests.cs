using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>"End session" on the overlay's home screen (I43a, ADR 0068): behind the release switch, only with the
/// launch-wait gate, always after a question; the alert speaks only when the stream goes on.</summary>
public sealed class OverlayEndSessionTests : OverlayHostTest
{
    private void OpenHome(bool on = true, bool gate = true)
    {
        Start(closeGame: true, endSession: on);
        Services.CanEnd = gate;
        Host.Open();
        Step();
        Journal.Clear();
    }

    [Fact]
    public void With_the_switch_off_the_row_is_not_drawn()
    {
        OpenHome(on: false);

        Surface.Model!.IsVisible(OverlayItem.EndSession).ShouldBeFalse();
        Surface.Model.IsAvailable(OverlayItem.EndSession).ShouldBeFalse();
    }

    [Fact]
    public void Without_the_gate_the_row_is_drawn_greyed_out_and_the_focus_skips_it()
    {
        OpenHome(gate: false);

        Surface.Model!.IsVisible(OverlayItem.EndSession).ShouldBeTrue();
        Surface.Model.IsAvailable(OverlayItem.EndSession).ShouldBeFalse();
        Press(GamepadButtons.DPadDown);
        Press(GamepadButtons.DPadDown);
        Surface.Model.Selected.ShouldBe(OverlayItem.CloseGame);
    }

    [Fact]
    public void B_cancels_the_question_and_nothing_happens()
    {
        OpenHome();

        Choose(OverlayItem.EndSession);
        Surface.Model!.ConfirmingEndSession.ShouldBeTrue();
        Press(GamepadButtons.B);

        Surface.Model.ConfirmingEndSession.ShouldBeFalse();
        Host.IsOpen.ShouldBeTrue();
        Journal.ShouldNotContain("app:end-session");
    }

    [Fact]
    public void A_lets_the_game_run_closes_the_overlay_and_only_then_ends_the_session()
    {
        OpenHome();

        Choose(OverlayItem.EndSession);
        Press(GamepadButtons.A);

        Host.IsOpen.ShouldBeFalse();
        int unfreeze = Journal.IndexOf("unfreeze:200");
        unfreeze.ShouldBeGreaterThanOrEqualTo(0);
        Journal.IndexOf("surface:close").ShouldBeGreaterThan(unfreeze);
        Journal.IndexOf("app:end-session").ShouldBeGreaterThan(Journal.IndexOf("surface:close"));
        Services.CloseGameAlert!.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);
    }

    [Fact]
    public void A_game_that_did_not_close_is_said_on_the_alert()
    {
        OpenHome();
        Services.EndResult = new EndSessionOutcome(EndSessionResult.GameStillOpen, "Charlie");

        Choose(OverlayItem.EndSession);
        Press(GamepadButtons.A);

        CloseGameAlertView alert = Services.CloseGameAlert!.Snapshot();
        alert.Kind.ShouldBe(CloseGameAlertKind.EndSessionStopped);
        alert.EndSession.ShouldBe(EndSessionResult.GameStillOpen);
        alert.GameName.ShouldBe("Charlie");
    }

    [Fact]
    public void After_Restore_now_the_row_is_greyed_out()
    {
        OpenHome();
        Surface.Model!.IsAvailable(OverlayItem.EndSession).ShouldBeTrue();

        Surface.Model.MarkRestored();

        Surface.Model.IsAvailable(OverlayItem.EndSession).ShouldBeFalse();
    }
}

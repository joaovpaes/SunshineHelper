using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>"End session" on the overlay's home screen (I43a, ADR 0068): only with the
/// launch-wait gate, always after a question; the alert speaks only when the stream goes on.</summary>
public sealed class OverlayEndSessionTests : OverlayHostTest
{
    private void OpenHome(bool gate = true)
    {
        Start();
        Services.CanEnd = gate;
        Host.Open();
        Step();
        Journal.Clear();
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
    public void A_closes_the_overlay_lets_the_game_run_and_only_then_ends_the_session()
    {
        OpenHome();

        Choose(OverlayItem.EndSession);
        Press(GamepadButtons.A);

        Host.IsOpen.ShouldBeFalse();
        int close = Journal.IndexOf("surface:close");
        close.ShouldBeGreaterThanOrEqualTo(0);
        int unfreeze = Journal.IndexOf("unfreeze:200");
        unfreeze.ShouldBeGreaterThan(close);
        Journal.IndexOf("app:end-session").ShouldBeGreaterThan(unfreeze);
        Services.CloseGameAlert!.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);
    }

    /// <param name="curtain">Whether the profile has the curtain; null when the app runs without one (<c>--ui-test</c>).</param>
    /// <param name="shown">What the alert says meanwhile.</param>
    [Theory]
    [InlineData(true, CloseGameAlertKind.Hidden)]
    [InlineData(false, CloseGameAlertKind.EndingSession)]
    [InlineData(null, CloseGameAlertKind.EndingSession)]
    public void The_alert_says_the_session_is_ending_only_when_the_curtain_does_not(bool? curtain, CloseGameAlertKind shown)
    {
        OpenHome();
        if (curtain is { } on)
        {
            Services.Live.StreamStarting("Sala", "tv-4k", on);
        }

        CloseGameAlertKind? meanwhile = null;
        Services.OnEnd = () => meanwhile = Services.CloseGameAlert!.Snapshot().Kind;

        Choose(OverlayItem.EndSession);
        Press(GamepadButtons.A);

        meanwhile.ShouldBe(shown);
    }

    // CE5 (ADR 0070): no curtain comes up in the desktop mode, so the alert says it.
    [Fact]
    public void In_the_desktop_mode_the_alert_says_the_session_is_ending()
    {
        OpenHome();
        Services.Live.StreamStarting("Sala", "tv-4k", curtain: true);
        Services.Live.DesktopOpened();
        CloseGameAlertKind? meanwhile = null;
        Services.OnEnd = () => meanwhile = Services.CloseGameAlert!.Snapshot().Kind;

        Choose(OverlayItem.EndSession);
        Press(GamepadButtons.A);

        meanwhile.ShouldBe(CloseGameAlertKind.EndingSession);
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

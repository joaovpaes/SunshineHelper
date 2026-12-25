using Shouldly;
using SunshineHelper.Application.DesktopMode;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>"Desktop mode" on the Problem tab (CE5, docs/adr/0070-modo-desktop-para-corrigir-erros.md).</summary>
public sealed class OverlayDesktopModeTests : OverlayHostTest
{
    [Theory]
    [InlineData(true, true, false, true)]
    [InlineData(false, true, false, false)] // The switch is off.
    [InlineData(true, false, false, false)] // Not Playnite's stream: Windows is on the screen already.
    [InlineData(true, true, true, false)] // In the mode: the way out is "Back to Playnite".
    public void The_row_is_there_only_when_it_has_something_to_show(bool on, bool gate, bool already, bool there)
    {
        OpenProblem(on, gate, already);

        Surface.Model!.IsVisible(OverlayItem.DesktopMode).ShouldBe(there);
        Press(GamepadButtons.DPadDown);
        Surface.Model.Selected.ShouldBe(there ? OverlayItem.DesktopMode : OverlayItem.Package);
    }

    [Fact]
    public void B_cancels_the_question_and_nothing_happens()
    {
        OpenProblem();

        Press(GamepadButtons.DPadDown);
        Press(GamepadButtons.A);
        Surface.Model!.ConfirmingDesktopMode.ShouldBeTrue();
        Press(GamepadButtons.RightShoulder);
        Surface.Model.Screen.ShouldBe(OverlayScreen.Problem, "the tabs wait for the answer");
        Press(GamepadButtons.B);

        Surface.Model.ConfirmingDesktopMode.ShouldBeFalse();
        Host.IsOpen.ShouldBeTrue();
        Journal.ShouldNotContain("app:desktop");
    }

    [Fact]
    public void A_shows_Windows_behind_the_overlay_then_closes_it_and_keeps_the_game_frozen()
    {
        OpenProblem();
        Services.OnDesktop = () => Host.IsOpen.ShouldBeTrue("what goes wrong is said on it");

        Confirm();

        Journal.ShouldBe(["app:desktop", "surface:close"]);
        Host.IsOpen.ShouldBeFalse();
        HoldTimer.Running.ShouldBeTrue();
        Services.Pause.IsPaused.ShouldBeTrue();
    }

    [Theory]
    [InlineData(DesktopModeResult.GameStays, "Overlay.DesktopMode.GameStays")]
    [InlineData(DesktopModeResult.NoStream, "Overlay.DesktopMode.Failed")]
    public void When_it_does_not_open_the_overlay_stays_and_says_why(DesktopModeResult answer, string note)
    {
        OpenProblem();
        Services.DesktopAnswer = answer;

        Confirm();

        Host.IsOpen.ShouldBeTrue();
        Surface.View!.ToString().ShouldContain(note);
        Press(GamepadButtons.DPadUp);
        Surface.Model!.Selected.ShouldBe(OverlayItem.Restore, "the controller still works");
    }

    [Fact]
    public void An_overlay_that_closed_meanwhile_is_not_closed_again()
    {
        OpenProblem();
        Services.OnDesktop = Host.Close;

        Confirm();

        Journal.Count(line => line == "surface:close").ShouldBe(1);
    }

    [Fact]
    public void An_overlay_opened_meanwhile_stays_open()
    {
        OpenProblem();
        Services.OnDesktop = () =>
        {
            Host.Close();
            Host.Open();
        };

        Confirm();
        Step();

        Host.IsOpen.ShouldBeTrue("the answer was for the one before");
    }

    [Fact]
    public void After_Restore_now_there_is_nothing_hidden_to_show()
    {
        OpenProblem();

        Surface.Model!.MarkRestored();

        Surface.Model.IsVisible(OverlayItem.DesktopMode).ShouldBeFalse();
    }

    private void OpenProblem(bool on = true, bool gate = true, bool already = false)
    {
        Start();
        Services.Settings.Publish(Services.Settings.Current with { Features = new FeatureSettings().With(FeatureCatalog.DesktopModeKey, on) });
        Services.CanEnd = gate;
        Services.Live.StreamStarting("Sala", "tv-4k", curtain: true);
        if (already)
        {
            Services.Live.DesktopOpened();
        }

        Host.Open();
        Step();
        Press(GamepadButtons.LeftShoulder);
        Surface.Model!.Screen.ShouldBe(OverlayScreen.Problem);
        Journal.Clear();
    }

    private void Confirm()
    {
        Press(GamepadButtons.DPadDown);
        Press(GamepadButtons.A);
        Press(GamepadButtons.A);
    }
}

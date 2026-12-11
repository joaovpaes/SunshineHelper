using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>"Mark problem" from the overlay (T3b, ADR 0037): behind the release switch.</summary>
public sealed class OverlayMarkProblemTests : OverlayHostTest
{
    [Fact]
    public void With_the_switch_off_the_entry_is_not_there()
    {
        Start();
        Host.Open();
        Step();

        Surface.Model!.IsVisible(OverlayScreen.Problem).ShouldBeFalse();
    }

    [Fact]
    public void With_the_switch_on_A_on_the_entry_marks_the_problem_from_the_overlay()
    {
        Start(markProblem: true);
        Host.Open();
        Step();
        Journal.Clear();

        Surface.Model!.IsVisible(OverlayScreen.Problem).ShouldBeTrue();
        GoTo(OverlayScreen.Problem);
        Press(GamepadButtons.A);

        SpinWait.SpinUntil(() => Journal.Contains("app:mark-problem:Overlay"), TimeSpan.FromSeconds(5)).ShouldBeTrue();
    }

    [Fact]
    public void The_probe_tells_the_screen_the_row_and_the_note_for_the_ui_test()
    {
        Start(markProblem: true);
        Host.Open();
        Step();

        Host.Probe.Screen.ShouldBe(OverlayScreen.Home);
        Host.Probe.Selected.ShouldNotBeNull();
        Host.Probe.Confirming.ShouldBeFalse();
        Host.Probe.Note.ShouldBeNull();
    }
}

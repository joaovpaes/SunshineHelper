using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Overlay;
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

        Surface.Model!.IsVisible(OverlayItem.MarkProblem).ShouldBeFalse();
    }

    [Fact]
    public void With_the_switch_on_A_on_the_entry_marks_the_problem_from_the_overlay()
    {
        Start(markProblem: true);
        Host.Open();
        Step();
        Journal.Clear();

        Choose(OverlayItem.MarkProblem);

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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_mark_that_was_not_kept_is_a_warning(bool throws)
    {
        Start(markProblem: true);
        Services.MarkAnswer = () => throws
            ? throw new InvalidOperationException("broken")
            : new ProblemMark(false, string.Empty, "-", 0, false);
        Host.Open();
        Step();

        Choose(OverlayItem.MarkProblem);

        SpinWait.SpinUntil(() => Host.Probe.NoteKind == OverlayNoteKind.Warn, TimeSpan.FromSeconds(5)).ShouldBeTrue();
        Host.Probe.Note.ShouldBe("Overlay.MarkProblem.Failed");
        Host.IsOpen.ShouldBeTrue();
    }

    [Fact]
    public void A_second_A_while_the_first_mark_is_made_does_not_make_another()
    {
        Start(markProblem: true);
        using var ready = new ManualResetEventSlim();
        Services.MarkAnswer = () =>
        {
            ready.Wait(TimeSpan.FromSeconds(5));
            return new ProblemMark(true, "problema-test", "-", 0, false);
        };
        Host.Open();
        Step();
        Choose(OverlayItem.MarkProblem);
        SpinWait.SpinUntil(() => Journal.Contains("app:mark-problem:Overlay"), TimeSpan.FromSeconds(5)).ShouldBeTrue();

        Press(GamepadButtons.A);
        ready.Set();

        SpinWait.SpinUntil(() => Host.Probe.Note == "Overlay.MarkProblem.Saved", TimeSpan.FromSeconds(5)).ShouldBeTrue();
        Journal.Count(line => line == "app:mark-problem:Overlay").ShouldBe(1);
    }

    [Fact]
    public void The_mark_is_told_while_it_is_made_shows_when_done_and_another_can_be_made_after()
    {
        Start(markProblem: true);
        using var ready = new ManualResetEventSlim();
        Services.MarkAnswer = () =>
        {
            ready.Wait(TimeSpan.FromSeconds(5));
            return new ProblemMark(true, "problema-test", "-", 0, false);
        };
        Host.Open();
        Step();

        Choose(OverlayItem.MarkProblem);
        Surface.View!.Note.ShouldBe("Overlay.MarkProblem.Working");
        Press(GamepadButtons.A); // Already being made: does not count.
        ready.Set();

        // On screen without another frame.
        SpinWait.SpinUntil(() => Surface.View!.Note == "Overlay.MarkProblem.Saved", TimeSpan.FromSeconds(5)).ShouldBeTrue();

        Press(GamepadButtons.A);
        SpinWait.SpinUntil(() => Surface.View!.Note == "Overlay.MarkProblem.Saved", TimeSpan.FromSeconds(5)).ShouldBeTrue();
        Journal.Count(line => line == "app:mark-problem:Overlay").ShouldBe(2);
    }

    [Fact]
    public void An_error_while_marking_goes_to_the_log()
    {
        Start(markProblem: true);
        Services.MarkAnswer = () => throw new InvalidOperationException("broken");
        Host.Open();
        Step();

        Choose(OverlayItem.MarkProblem);

        SpinWait.SpinUntil(() => Host.Probe.NoteKind == OverlayNoteKind.Warn, TimeSpan.FromSeconds(5)).ShouldBeTrue();
        Warned("mark from the overlay failed: InvalidOperationException").ShouldBeTrue();
    }
}

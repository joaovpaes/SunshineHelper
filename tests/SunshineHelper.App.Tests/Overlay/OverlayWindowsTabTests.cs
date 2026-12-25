using Shouldly;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>The Windows tab of the open overlay (REF1): how the list is kept up to date and what the note says after
/// X (close) and Y (end). The order of the calls around the pause is in <see cref="OverlayHostActionsTests"/>.</summary>
public sealed class OverlayWindowsTabTests : OverlayHostTest
{
    private WindowsModel Windows => Surface.Model!.Windows!;

    /// <summary>Opens the Windows tab with one program that the stream opened, besides the game.</summary>
    private void OpenWithATool(bool elevated = false)
    {
        OpenReady();
        Show(Env.Start(400, "tool", Game.StartedAt), OtherWindow, elevated);
        GoTo(OverlayScreen.Windows);
        Journal.Clear();
    }

    private void AskAndConfirm(GamepadButtons button)
    {
        Press(button);
        Windows.Confirming.ShouldNotBeNull();
        Press(GamepadButtons.A);
    }

    [Fact]
    public void Entering_the_tab_reads_the_list_and_it_is_read_again_every_2_seconds()
    {
        OpenReady();
        Windows.Windows.ShouldBeEmpty();
        Show(Other, OtherWindow);

        GoTo(OverlayScreen.Windows);

        Windows.Windows.Count.ShouldBe(1);
        int reads = Services.WindowList.Reads;

        Clock.Advance(TimeSpan.FromMilliseconds(1900));
        Frame.Fire();
        Services.WindowList.Reads.ShouldBe(reads);

        Clock.Advance(TimeSpan.FromMilliseconds(100));
        Frame.Fire();
        Services.WindowList.Reads.ShouldBe(reads + 1);
    }

    [Fact]
    public void A_list_Windows_refuses_is_empty_and_the_overlay_opens()
    {
        Start();
        Services.WindowList.Error = new InvalidOperationException("no list");

        Host.Open();
        Step();

        Host.IsOpen.ShouldBeTrue();
        Windows.Windows.ShouldBeEmpty();
        Warned("could not list the windows: no list").ShouldBeTrue();
    }

    [Fact]
    public void A_session_that_cannot_be_read_keeps_the_list_there_was()
    {
        OpenReady();
        Show(Other, OtherWindow);
        GoTo(OverlayScreen.Windows);
        SessionStore.ThrowOnRead = new InvalidOperationException("no session");

        Clock.Advance(TimeSpan.FromMilliseconds(2016));
        Frame.Fire();

        Windows.Windows.Count.ShouldBe(1);
        Warned("could not refresh the list: no session").ShouldBeTrue();
        Host.IsOpen.ShouldBeTrue();
    }

    [Fact]
    public void X_asks_the_window_to_close_and_says_it_asked()
    {
        Desktop.Texts["Overlay.Windows.Result.Requested"] = "asked {0}";
        OpenWithATool();

        AskAndConfirm(GamepadButtons.X);

        Env.Calls.ShouldContain("closeWindow:400:3000");
        Surface.View!.Note.ShouldBe("asked tool");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Ok);
        Surface.View.Busy.ShouldBeFalse();
    }

    [Fact]
    public void Y_ends_the_program_and_takes_its_line_away()
    {
        Desktop.Texts["Overlay.Windows.Result.Ended"] = "ended {0}";
        OpenWithATool();

        AskAndConfirm(GamepadButtons.Y);

        Env.Calls.ShouldContain("killTree:400");
        Surface.View!.Note.ShouldBe("ended tool");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Ok);
        Windows.Windows.ShouldBeEmpty();
    }

    /// <summary>Opens the tab on a program that was open before the stream, with the switch of CE4 as given.</summary>
    private void OpenWithTheBrowser(bool on)
    {
        OpenReady();
        Services.Settings.Publish(Services.Settings.Current with { Features = new FeatureSettings().With(FeatureCatalog.EndOpenedBeforeKey, on) });
        Services.WindowList.Windows.Add(new DesktopWindow(OtherWindow, "News", Other, false, false) { InWindowsFolder = false });
        GoTo(OverlayScreen.Windows);
        Journal.Clear();
    }

    [Fact]
    public void Y_ends_a_program_that_was_open_before_the_stream_and_the_game_stays_frozen()
    {
        OpenWithTheBrowser(on: true);
        Env.Children[Other.Id] = [Game];

        Press(GamepadButtons.Y);
        Windows.ConfirmsOpenedBefore.ShouldBeTrue();
        Env.Calls.ShouldNotContain(call => call.StartsWith("kill", StringComparison.Ordinal));
        Press(GamepadButtons.A);

        Env.Calls.ShouldContain("killOne:300");
        Env.Running.ShouldContain(Game);
        Journal.ShouldNotContain(line => line.StartsWith("unfreeze", StringComparison.Ordinal));
        Surface.View!.Note.ShouldBe("Overlay.Windows.Result.Ended");
        Windows.Windows.ShouldBeEmpty();
    }

    [Fact]
    public void With_the_switch_off_Y_refuses_it_without_a_question()
    {
        OpenWithTheBrowser(on: false);

        Press(GamepadButtons.Y);

        Windows.Confirming.ShouldBeNull();
        Windows.Refused.ShouldBe(WindowActionBlock.StartedBeforeSession);
    }

    [Fact]
    public void A_program_that_started_Playnite_is_refused_with_the_reason()
    {
        OpenWithTheBrowser(on: true);
        Env.Children[Other.Id] = [new(301, "Playnite.DesktopApp", Other.StartedAt)];

        AskAndConfirm(GamepadButtons.Y);

        Surface.View!.Note.ShouldBe("Overlay.Windows.Block.HoldsStream");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Warn);
        Env.Calls.ShouldNotContain(call => call.StartsWith("kill", StringComparison.Ordinal));
    }

    [Fact]
    public void B_on_the_question_leaves_the_program_alone()
    {
        OpenWithATool();
        Press(GamepadButtons.Y);

        Press(GamepadButtons.B);

        Windows.Confirming.ShouldBeNull();
        Surface.Model!.Screen.ShouldBe(OverlayScreen.Windows);
        Env.Calls.ShouldNotContain(call => call.StartsWith("kill", StringComparison.Ordinal));
    }

    [Fact]
    public void A_program_that_survives_is_a_warning()
    {
        OpenWithATool();
        Env.Unkillable.Add(400);

        AskAndConfirm(GamepadButtons.Y);

        Surface.View!.Note.ShouldBe("Overlay.Windows.Result.Failed");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Warn);
    }

    [Fact]
    public void A_program_that_left_meanwhile_is_only_information()
    {
        OpenWithATool();
        Press(GamepadButtons.X);
        Env.Running.RemoveAll(process => process.Id == 400);

        Press(GamepadButtons.A);

        Surface.View!.Note.ShouldBe("Overlay.Windows.Result.Gone");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Info);
    }

    [Fact]
    public void The_stream_ending_between_the_question_and_the_answer_blocks_Y()
    {
        OpenWithATool();
        Press(GamepadButtons.Y);
        SessionStore.Content = null;

        Press(GamepadButtons.A);

        Surface.View!.Note.ShouldBe("Overlay.Windows.Block.NoSession");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Warn);
        Env.Calls.ShouldNotContain(call => call.StartsWith("kill", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(GamepadButtons.X, "close failed: broken")]
    [InlineData(GamepadButtons.Y, "end failed: broken")]
    public void An_error_nobody_expected_says_so_and_the_tab_goes_on_working(GamepadButtons button, string line)
    {
        OpenWithATool();
        Press(button);
        Services.WindowList.Error = new InvalidOperationException("broken");

        Press(GamepadButtons.A);

        Surface.View!.Note.ShouldBe("Overlay.Windows.Error");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Warn);
        Warned(line).ShouldBeTrue();
        Windows.IsBusy.ShouldBeFalse();

        Press(GamepadButtons.B);
        Surface.Model!.Screen.ShouldBe(OverlayScreen.Home);
    }

    [Fact]
    public void A_minimized_window_is_restored_before_it_comes_to_the_front()
    {
        OpenReady();
        Show(Other, OtherWindow);
        Desktop.Minimized.Add(OtherWindow);
        GoTo(OverlayScreen.Windows);
        Journal.Clear();

        Press(GamepadButtons.A);

        Journal.ShouldBe(["restore:3000", "focus:3000", "surface:close"]);
        Logged("brought 'chrome' to the front (first request, restored from minimized)").ShouldBeTrue();
    }
}

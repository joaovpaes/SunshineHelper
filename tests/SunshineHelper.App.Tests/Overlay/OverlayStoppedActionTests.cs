using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Protocol;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>An action that stops halfway, by an error nobody expected or by a cancellation (D-OVERLAY-PRESO-NO-ERRO): the
/// note says it did not work, and the buttons answer again. Before, not even B closed the overlay, and the game stayed
/// paused behind it until the stream ended.</summary>
public sealed class OverlayStoppedActionTests : OverlayHostTest
{
    private const int PlayniteWindow = 4000;

    /// <summary>Opens the overlay with every row there is, up to the press that asks for <paramref name="request"/>, and
    /// says which button that is.</summary>
    private GamepadButtons GoUpTo(OverlayRequest request)
    {
        bool newDevice = request == OverlayRequest.CreateProfile;
        Start(fpsLimit: 30, hideCursor: true, playniteLauncher: true, clientName: newDevice ? "Fire TV" : "Sala");
        if (newDevice)
        {
            // The profile a new one is copied from.
            Services.Settings.Publish(Services.Settings.Current with { DefaultProfileId = "tv-4k" });
        }

        Services.CanEnd = true;
        Services.RtssOsd = true;
        Services.CursorHidden = true;
        Services.Rtss = RtssWarning.CanOpen;
        Show(Game, GameWindow);
        Show(Env.Start(100, "Playnite.FullscreenApp", Game.StartedAt.AddMinutes(-5)), PlayniteWindow);
        Host.Open();
        Step();
        Services.Pause.IsPaused.ShouldBeTrue();
        return Reach(request);
    }

    /// <summary>From the home screen up to the press that asks for <paramref name="request"/>; says which button that is.</summary>
    private GamepadButtons Reach(OverlayRequest request)
    {
        switch (request)
        {
            case OverlayRequest.RestoreNow:
                Choose(OverlayItem.Restore);
                return GamepadButtons.A;
            case OverlayRequest.CreateProfile:
                GoTo(OverlayScreen.Profiles);
                Down(() => Surface.Model!.Profiles!.IsCreateSelected);
                Press(GamepadButtons.A);
                Surface.Model!.NewProfile.ShouldNotBeNull();
                return GamepadButtons.A;
            case OverlayRequest.ApplyChange:
                GoTo(OverlayScreen.Adjust);
                Press(GamepadButtons.DPadRight);
                Surface.Model!.Adjust!.HasPending.ShouldBeTrue();
                return GamepadButtons.A;
            case OverlayRequest.SaveControl:
                GoTo(OverlayScreen.Control);
                Down(() => Surface.Model!.Control!.SelectedRow.ComboId == ControllerSettings.OverlayComboId);
                Press(GamepadButtons.A);
                Down(() => Surface.Model!.Control!.SelectedRow.Kind == ControlRowKind.HoldTime);
                return GamepadButtons.DPadRight;
            case OverlayRequest.SaveProfile:
                GoTo(OverlayScreen.Adjust);
                Press(GamepadButtons.X);
                Surface.Model!.Adjust!.SavePlan.ShouldNotBeNull();
                return GamepadButtons.A;
            case OverlayRequest.ToggleRtssOsd:
                GoTo(OverlayScreen.Adjust);
                Down(() => Surface.Model!.Adjust!.Selected == AdjustField.RtssOsd);
                return GamepadButtons.A;
            case OverlayRequest.ToggleMouse:
                GoTo(OverlayScreen.Adjust);
                Down(() => Surface.Model!.Adjust!.Selected == AdjustField.Mouse);
                return GamepadButtons.A;
            case OverlayRequest.OpenRtss:
                Press(GamepadButtons.DPadUp);
                Surface.Model!.Selected.ShouldBe(OverlayItem.OpenRtss);
                return GamepadButtons.A;
            case OverlayRequest.CloseWindow or OverlayRequest.EndWindow:
                GoTo(OverlayScreen.Windows);
                Press(request == OverlayRequest.CloseWindow ? GamepadButtons.X : GamepadButtons.Y);
                Surface.Model!.Windows!.Confirming.ShouldNotBeNull();
                return GamepadButtons.A;
            case OverlayRequest.BringWindowToFront:
                GoTo(OverlayScreen.Windows);
                return GamepadButtons.A;
            case OverlayRequest.CloseGame:
                Choose(OverlayItem.CloseGame);
                return GamepadButtons.A;
            case OverlayRequest.EndSession:
                Choose(OverlayItem.EndSession);
                return GamepadButtons.A;
            default:
                Surface.Model!.Selected.ShouldBe(OverlayItem.BackToPlaynite);
                return GamepadButtons.A;
        }
    }

    /// <summary>Makes what <paramref name="request"/> asks of the app fail with <paramref name="error"/>; null = it works again.</summary>
    private void FailWith(OverlayRequest request, Exception? error)
    {
        Action? fail = error is null ? null : () => throw error;
        switch (request)
        {
            case OverlayRequest.SaveControl or OverlayRequest.SaveProfile or OverlayRequest.CreateProfile:
                Services.SaveError = error;
                break;
            case OverlayRequest.ToggleRtssOsd or OverlayRequest.ToggleMouse or OverlayRequest.OpenRtss:
                Services.OnRow = fail;
                break;
            case OverlayRequest.RestoreNow:
                Services.RestoreAnswer = () => error is null ? new ChannelResponse { Ok = true } : throw error;
                break;
            case OverlayRequest.ApplyChange:
                Services.OnChange = fail;
                break;
            case OverlayRequest.CloseWindow or OverlayRequest.EndWindow:
                SessionStore.ThrowOnRead = error;
                break;
            case OverlayRequest.CloseGame or OverlayRequest.EndSession:
                Services.Pauser.OnUnfreeze = fail;
                break;
            default:
                Desktop.OnFocus = fail;
                break;
        }
    }

    /// <summary>Presses the button that asks. What leaves the overlay waits for it to be up before doing anything.</summary>
    private void Ask(GamepadButtons button)
    {
        Press(button);
        Clock.Advance(TimeSpan.FromMilliseconds(100));
    }

    /// <summary>The stream ends, and the overlay notices it and closes, once no button is down.</summary>
    private void EndStream()
    {
        SessionStore.Content = null;
        Clock.Advance(TimeSpan.FromSeconds(1));
        Frame.Fire();
        Services.Gamepad.Held = GamepadButtons.None;
        Clock.Advance(TimeSpan.FromMilliseconds(100));
        Host.IsOpen.ShouldBeFalse();
    }

    /// <summary>Asks to save the time of the overlay's combo, which is not done until the answer of the result.</summary>
    private TaskCompletionSource StartSavingControl()
    {
        TaskCompletionSource saving = Services.SaveHold = new TaskCompletionSource();
        GoTo(OverlayScreen.Control);
        Down(() => Surface.Model!.Control!.SelectedRow.ComboId == ControllerSettings.OverlayComboId);
        Press(GamepadButtons.A);
        Down(() => Surface.Model!.Control!.SelectedRow.Kind == ControlRowKind.HoldTime);
        Press(GamepadButtons.DPadRight);
        Surface.View!.Busy.ShouldBeTrue();
        return saving;
    }

    private void Down(Func<bool> there)
    {
        for (int i = 0; i < 20 && !there(); i++)
        {
            Press(GamepadButtons.DPadDown);
        }

        there().ShouldBeTrue();
    }

    private void ShouldBeFreeAndSay(string note)
    {
        Host.IsOpen.ShouldBeTrue();
        Surface.View!.Busy.ShouldBeFalse();
        Surface.View.Note.ShouldBe(note);
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Warn);
    }

    /// <summary>B as many times as it takes to go home and out.</summary>
    private void LeaveWithB()
    {
        for (int i = 0; i < 4 && Host.IsOpen; i++)
        {
            Press(GamepadButtons.B);
        }

        Host.IsOpen.ShouldBeFalse();
    }

    [Theory]
    [InlineData(OverlayRequest.SaveProfile, "Overlay.Adjust.SaveFailed", "save to profile")]
    [InlineData(OverlayRequest.CreateProfile, "Overlay.NewProfile.Failed", "create profile")]
    [InlineData(OverlayRequest.SaveControl, "Overlay.Control.SaveFailed", "save control")]
    [InlineData(OverlayRequest.OpenRtss, "Overlay.Rtss.Failed", "open RTSS")]
    [InlineData(OverlayRequest.ToggleRtssOsd, "Overlay.RtssOsd.Failed", "toggle RTSS statistics")]
    [InlineData(OverlayRequest.ToggleMouse, "Overlay.Mouse.Failed", "toggle mouse pointer")]
    [InlineData(OverlayRequest.BringWindowToFront, "Overlay.Windows.FocusRefused", "bring window to front")]
    [InlineData(OverlayRequest.BackToPlaynite, "Overlay.Windows.FocusRefused", "back to Playnite")]
    public void After_an_error_nobody_expected_the_note_says_so_and_B_closes_the_overlay(OverlayRequest request, string note, string what)
    {
        GamepadButtons button = GoUpTo(request);
        FailWith(request, new NotSupportedException("broken"));

        Ask(button);

        ShouldBeFreeAndSay(note);
        Logged("[9010] " + what + " failed in the background: NotSupportedException: broken").ShouldBeTrue();
        Services.Lines.Lines(DiagnosticEvents.OverlayActionStopped).ShouldBe([what + " stopped halfway; the buttons work again"]);

        FailWith(request, null);
        LeaveWithB();
        Services.Pause.IsPaused.ShouldBeFalse();
    }

    [Theory]
    [InlineData(OverlayRequest.RestoreNow, "Overlay.RestoreFailed")]
    [InlineData(OverlayRequest.ApplyChange, "Overlay.ChangeFailed")]
    [InlineData(OverlayRequest.CloseWindow, "Overlay.Windows.Error")]
    [InlineData(OverlayRequest.EndWindow, "Overlay.Windows.Error")]
    [InlineData(OverlayRequest.SaveProfile, "Overlay.Adjust.SaveFailed")]
    public void A_cancelled_action_gives_the_buttons_back_too(OverlayRequest request, string note)
    {
        GamepadButtons button = GoUpTo(request);
        FailWith(request, new OperationCanceledException("stopped"));

        Ask(button);

        ShouldBeFreeAndSay(note);
        Services.Lines.Lines(DiagnosticEvents.OverlayActionStopped).ShouldHaveSingleItem();

        FailWith(request, null);
        LeaveWithB();
    }

    /// <summary>These two let the game run only with the window gone (FL4): there is no overlay left to hold the buttons or to
    /// say a note.</summary>
    [Theory]
    [InlineData(OverlayRequest.CloseGame)]
    [InlineData(OverlayRequest.EndSession)]
    public void What_closes_the_game_and_is_cancelled_closes_nothing_and_the_next_opening_works(OverlayRequest request)
    {
        GamepadButtons button = GoUpTo(request);
        FailWith(request, new OperationCanceledException("stopped"));

        Ask(button);

        Host.IsOpen.ShouldBeFalse();
        Journal.ShouldNotContain("app:end-session");
        Env.Calls.ShouldNotContain(call => call.StartsWith("closeWindow", StringComparison.Ordinal));

        FailWith(request, null);
        Host.Open();
        Step();
        Surface.View!.Busy.ShouldBeFalse();
        LeaveWithB();
        Services.Pause.IsPaused.ShouldBeFalse();
    }

    [Theory]
    [InlineData(OverlayRequest.SaveProfile)]
    [InlineData(OverlayRequest.SaveControl)]
    [InlineData(OverlayRequest.ApplyChange)]
    [InlineData(OverlayRequest.CloseWindow)]
    public void The_same_action_works_when_it_is_asked_again(OverlayRequest request)
    {
        GamepadButtons button = GoUpTo(request);
        FailWith(request, new OperationCanceledException("stopped"));
        Press(button);
        FailWith(request, null);

        if (request is OverlayRequest.SaveProfile or OverlayRequest.CloseWindow)
        {
            // The question is asked again.
            Press(GamepadButtons.X);
        }

        Press(button);

        Surface.View!.NoteKind.ShouldBe(OverlayNoteKind.Ok);
    }

    [Fact]
    public void The_note_of_a_save_that_stopped_says_the_cause()
    {
        Desktop.Texts["Overlay.Adjust.SaveFailed"] = "not saved: {0}";
        GamepadButtons button = GoUpTo(OverlayRequest.SaveProfile);
        FailWith(OverlayRequest.SaveProfile, new System.ComponentModel.Win32Exception(5));

        Press(button);

        ShouldBeFreeAndSay("not saved: " + FailureCause.Windows);
    }

    [Fact]
    public void A_profile_already_made_is_not_told_as_a_failure_when_the_session_cannot_switch_to_it()
    {
        Desktop.Texts["Overlay.NewProfile.CreatedForNext"] = "next time: {0}";
        GamepadButtons button = GoUpTo(OverlayRequest.CreateProfile);
        Services.OnChange = () => throw new NotSupportedException("broken");

        Press(button);

        Services.Settings.Current.Profiles.Count.ShouldBe(3);
        Surface.View!.Note.ShouldBe("next time: Fire TV");
        Surface.View.Busy.ShouldBeFalse();
        Warned("the session keeps the profile it had: broken").ShouldBeTrue();
        Services.Lines.Lines(DiagnosticEvents.OverlayActionStopped).ShouldBeEmpty();
    }

    [Fact]
    public void What_stops_after_the_buttons_were_given_back_does_not_change_the_note()
    {
        GamepadButtons button = GoUpTo(OverlayRequest.CloseWindow);

        // The window is asked to close, and only the look at the list that follows is cancelled.
        Env.OnCloseWindow = () => SessionStore.ThrowOnRead = new OperationCanceledException("stopped");
        Press(button);

        Surface.View!.Note.ShouldBe("Overlay.Windows.Result.Requested");
        Surface.View.NoteKind.ShouldBe(OverlayNoteKind.Ok);
        Services.Lines.Lines(DiagnosticEvents.OverlayActionStopped).ShouldBeEmpty();
    }

    [Fact]
    public void What_stops_after_the_buttons_were_given_back_leaves_the_next_action_alone()
    {
        GamepadButtons button = GoUpTo(OverlayRequest.CloseWindow);

        // The look at the list that follows takes long, and meanwhile the next press saves something.
        Env.OnCloseWindow = () => SessionStore.HoldReads = true;
        Press(button);
        SessionStore.HoldReads = false;
        Surface.View!.Busy.ShouldBeFalse();
        Press(GamepadButtons.B);
        TaskCompletionSource saving = StartSavingControl();

        SessionStore.ReleaseReads(new OperationCanceledException("stopped"));

        Surface.View!.Busy.ShouldBeTrue();
        Surface.View.Note.ShouldBe("Overlay.Control.Saving");
        Services.Lines.Lines(DiagnosticEvents.OverlayActionStopped).ShouldBeEmpty();

        saving.SetResult();
        Surface.View!.Note.ShouldBe("Overlay.Control.Saved");
    }

    [Fact]
    public void What_stops_after_another_opening_leaves_the_action_of_that_opening_alone()
    {
        string? session = SessionStore.Content;
        GamepadButtons button = GoUpTo(OverlayRequest.ApplyChange);
        TaskCompletionSource late = Services.Hold = new TaskCompletionSource();
        Press(button);
        EndStream();
        SessionStore.Content = session;

        Host.Open();
        Step();
        TaskCompletionSource saving = StartSavingControl();

        late.SetCanceled(TestContext.Current.CancellationToken);

        Surface.View!.Busy.ShouldBeTrue();
        Surface.View.Note.ShouldBe("Overlay.Control.Saving");

        saving.SetResult();
        Surface.View!.Note.ShouldBe("Overlay.Control.Saved");
    }

    [Theory]
    [InlineData(OverlayRequest.ApplyChange, "Overlay.ChangeFailed")]
    [InlineData(OverlayRequest.SaveControl, "Overlay.Control.SaveFailed")]
    [InlineData(OverlayRequest.CloseWindow, "Overlay.Windows.Error")]
    public void What_stops_after_one_of_another_opening_gave_its_buttons_back_does_not_leave_the_menu_waiting(OverlayRequest request, string note)
    {
        string? session = SessionStore.Content;
        GamepadButtons button = GoUpTo(request == OverlayRequest.SaveControl ? OverlayRequest.ApplyChange : OverlayRequest.SaveControl);
        TaskCompletionSource late = Services.Hold = Services.SaveHold = new TaskCompletionSource();
        Press(button);
        EndStream();
        SessionStore.Content = session;
        Host.Open();
        Step();
        button = Reach(request);
        TaskCompletionSource now = Services.Hold = Services.SaveHold = new TaskCompletionSource();
        SessionStore.HoldReads = request == OverlayRequest.CloseWindow;
        Press(button);
        Surface.View!.Busy.ShouldBeTrue();

        // The one of the opening before ends well, and with it the buttons come back too early.
        late.SetResult();
        Surface.View!.Busy.ShouldBeFalse();
        now.SetCanceled(TestContext.Current.CancellationToken);
        SessionStore.ReleaseReads(new OperationCanceledException("stopped"));

        ShouldBeFreeAndSay(note);
        Services.Lines.Lines(DiagnosticEvents.OverlayActionStopped).ShouldHaveSingleItem();
        LeaveWithB();
        Services.Pause.IsPaused.ShouldBeFalse();
    }

    [Fact]
    public void A_stream_that_ends_while_a_window_comes_to_the_front_is_not_an_action_that_stopped()
    {
        GamepadButtons button = GoUpTo(OverlayRequest.BringWindowToFront);
        Services.Gamepad.Held = button;
        Step();

        // The action waits for A to be up, and by then the overlay is closing: nothing is left to bring the window from.
        EndStream();

        Logged("brought 'Charlie' to the front").ShouldBeFalse();
        Services.Lines.Lines(DiagnosticEvents.OverlayActionStopped).ShouldBeEmpty();
    }

    [Fact]
    public void An_action_that_works_leaves_no_such_line()
    {
        GamepadButtons button = GoUpTo(OverlayRequest.SaveProfile);

        Press(button);

        Surface.View!.Note.ShouldBe("Overlay.Adjust.Saved");
        Services.Lines.Lines(DiagnosticEvents.OverlayActionStopped).ShouldBeEmpty();
    }
}

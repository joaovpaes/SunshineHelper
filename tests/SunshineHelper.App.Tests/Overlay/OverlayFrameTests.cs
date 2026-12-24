using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>The rest of a frame after a press (REF2g): nothing more when the overlay is on its way out, and the look of
/// each second as always for everything else.</summary>
public sealed class OverlayFrameTests : OverlayHostTest
{
    private const int PlayniteWindow = 4000;

    private void Open(int? fpsLimit = null, bool playniteLauncher = false, bool newDevice = false)
    {
        Start(fpsLimit: fpsLimit, hideCursor: true, playniteLauncher: playniteLauncher, clientName: newDevice ? "Fire TV" : "Sala");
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
        if (playniteLauncher)
        {
            Show(Env.Start(100, "Playnite.FullscreenApp", Game.StartedAt.AddMinutes(-5)), PlayniteWindow);
        }

        Host.Open();
        Step();
    }

    /// <summary>How many times the session was looked at in the frame of this press, with the look due in that same frame.
    /// Counted by the open game, read every 2 s.</summary>
    private int LooksIn(GamepadButtons button)
    {
        int looks = Services.Reads["game"];
        Clock.Advance(TimeSpan.FromSeconds(2));
        Services.Gamepad.Held = button;
        Frame.Fire();
        return Services.Reads["game"] - looks;
    }

    [Theory]
    [InlineData(OverlayRequest.Close)]
    [InlineData(OverlayRequest.BackToPlaynite)]
    [InlineData(OverlayRequest.CloseGame)]
    [InlineData(OverlayRequest.EndSession)]
    [InlineData(OverlayRequest.BringWindowToFront)]
    [InlineData(OverlayRequest.SendShortcut)]
    public void The_frame_of_what_leaves_the_overlay_ends_there(OverlayRequest request)
    {
        Open(playniteLauncher: true);
        switch (request)
        {
            case OverlayRequest.CloseGame:
                Choose(OverlayItem.CloseGame);
                break;
            case OverlayRequest.EndSession:
                Choose(OverlayItem.EndSession);
                break;
            case OverlayRequest.BringWindowToFront:
                GoTo(OverlayScreen.Windows);
                break;
            case OverlayRequest.SendShortcut:
                GoTo(OverlayScreen.Shortcuts);
                break;
            default:
                Surface.Model!.Selected.ShouldBe(OverlayItem.BackToPlaynite);
                break;
        }

        OverlayView? drawn = Surface.View;
        LooksIn(request == OverlayRequest.Close ? GamepadButtons.B : GamepadButtons.A).ShouldBe(0);
        Surface.View.ShouldBeSameAs(drawn);

        Services.Gamepad.Held = GamepadButtons.None;
        Clock.Advance(TimeSpan.FromMilliseconds(100));
        Host.IsOpen.ShouldBeFalse();
    }

    [Theory]
    [InlineData(OverlayRequest.RestoreNow)]
    [InlineData(OverlayRequest.ApplyChange)]
    [InlineData(OverlayRequest.SaveControl)]
    [InlineData(OverlayRequest.SaveProfile)]
    [InlineData(OverlayRequest.CreateProfile)]
    [InlineData(OverlayRequest.ToggleRtssOsd)]
    [InlineData(OverlayRequest.ToggleMouse)]
    [InlineData(OverlayRequest.OpenRtss)]
    [InlineData(OverlayRequest.CloseWindow)]
    public void The_frame_of_anything_else_goes_on(OverlayRequest request)
    {
        Open(fpsLimit: 30, newDevice: request == OverlayRequest.CreateProfile);
        var button = GamepadButtons.A;
        switch (request)
        {
            case OverlayRequest.RestoreNow:
                Choose(OverlayItem.Restore);
                break;
            case OverlayRequest.CreateProfile:
                GoTo(OverlayScreen.Profiles);
                Down(() => Surface.Model!.Profiles!.IsCreateSelected);
                Press(GamepadButtons.A);
                Surface.Model!.NewProfile.ShouldNotBeNull();
                break;
            case OverlayRequest.ApplyChange:
                GoTo(OverlayScreen.Adjust);
                Press(GamepadButtons.DPadRight);
                Surface.Model!.Adjust!.HasPending.ShouldBeTrue();
                break;
            case OverlayRequest.SaveControl:
                GoTo(OverlayScreen.Control);
                Down(() => Surface.Model!.Control!.SelectedRow.ComboId == ControllerSettings.OverlayComboId);
                Press(GamepadButtons.A);
                Down(() => Surface.Model!.Control!.SelectedRow.Kind == ControlRowKind.HoldTime);
                button = GamepadButtons.DPadRight;
                break;
            case OverlayRequest.SaveProfile:
                GoTo(OverlayScreen.Adjust);
                Press(GamepadButtons.X);
                Surface.Model!.Adjust!.SavePlan.ShouldNotBeNull();
                break;
            case OverlayRequest.ToggleRtssOsd:
                GoTo(OverlayScreen.Adjust);
                Down(() => Surface.Model!.Adjust!.Selected == AdjustField.RtssOsd);
                break;
            case OverlayRequest.ToggleMouse:
                GoTo(OverlayScreen.Adjust);
                Down(() => Surface.Model!.Adjust!.Selected == AdjustField.Mouse);
                break;
            case OverlayRequest.OpenRtss:
                Press(GamepadButtons.DPadUp);
                Surface.Model!.Selected.ShouldBe(OverlayItem.OpenRtss);
                break;
            default:
                GoTo(OverlayScreen.Windows);
                Press(GamepadButtons.X);
                Surface.Model!.Windows!.Confirming.ShouldNotBeNull();
                break;
        }

        string? before = Host.Probe.Note;
        LooksIn(button).ShouldBe(1);

        Host.IsOpen.ShouldBeTrue();
        Host.Probe.Note.ShouldNotBe(before);
    }

    private void Down(Func<bool> there)
    {
        for (int i = 0; i < 20 && !there(); i++)
        {
            Press(GamepadButtons.DPadDown);
        }

        there().ShouldBeTrue();
    }
}

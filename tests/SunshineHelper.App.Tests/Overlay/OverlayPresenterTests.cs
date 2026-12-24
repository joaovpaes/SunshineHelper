using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>What the overlay shows (REF2a): each opening starts clean, and what the app tells reaches the window.</summary>
public sealed class OverlayPresenterTests : OverlayHostTest
{
    [Fact]
    public void Opening_again_shows_nothing_of_the_opening_before()
    {
        Services.Now = new OverlayGame("Charlie", "Steam", null);
        Host.Open();
        Step();
        Choose(OverlayItem.Restore);
        Press(GamepadButtons.A);
        Surface.View!.Note.ShouldBe("Overlay.Restored");
        Surface.View.StatusIdle.ShouldBeTrue();
        Surface.View.NowPlaying.ShouldNotBeNull();
        Host.Close();
        Host.IsOpen.ShouldBeFalse();

        Host.Open();

        OverlayView first = Surface.View!;
        first.Note.ShouldBeNull();
        first.NoteKind.ShouldBe(OverlayNoteKind.None);
        first.StatusText.ShouldBe("Overlay.Status.Streaming");
        first.StatusIdle.ShouldBeFalse();
        first.NowPlaying.ShouldBeNull();
        first.Busy.ShouldBeFalse();
    }

    [Fact]
    public void The_window_is_told_the_frozen_game_and_that_Playnite_is_muted()
    {
        Services.PlayniteMuted = true;

        Host.Open();
        Step();

        Surface.View!.FrozenProcess.ShouldBe(Game);
        Surface.View.GameFrozen.ShouldBeTrue();
        Surface.View.PlayniteMuted.ShouldBeTrue();
    }

    public OverlayPresenterTests() => Start();
}

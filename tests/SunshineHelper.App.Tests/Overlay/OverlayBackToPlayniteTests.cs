using Shouldly;
using SunshineHelper.Application.Controller;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>"Back to Playnite" on the overlay's home screen (E19c-1, addendum of ADR 0021): behind
/// the release switch; Playnite comes to the front and the game stays frozen until it is back.</summary>
public sealed class OverlayBackToPlayniteTests : OverlayHostTest
{
    private const int PlayniteWindow = 4000;

    [Fact]
    public void With_the_switch_off_the_entry_says_soon_and_A_does_nothing()
    {
        Start();
        Host.Open();
        Step();

        Surface.Model!.IsAvailable(OverlayItem.BackToPlaynite).ShouldBeFalse();
        Surface.Model.Selected.ShouldNotBe(OverlayItem.BackToPlaynite);
    }

    [Fact]
    public void A_brings_Playnite_to_the_front_closes_the_overlay_and_keeps_the_game_frozen()
    {
        Start(backToPlaynite: true);
        Host.Open();
        Step();
        var playnite = Env.Start(100, "Playnite.FullscreenApp", Game.StartedAt.AddMinutes(-5));
        Show(playnite, PlayniteWindow);
        Journal.Clear();

        Choose(OverlayItem.BackToPlaynite);

        Journal.ShouldBe(["restore:4000", "focus:4000", "surface:close"]);
        Host.IsOpen.ShouldBeFalse();
        HoldTimer.Running.ShouldBeTrue();

        Desktop.ForegroundProcessId = playnite.Id;
        HoldTimer.Fire();
        Journal.ShouldNotContain("unfreeze:200");

        Desktop.ForegroundProcessId = Game.Id;
        HoldTimer.Fire();
        Journal.ShouldContain("unfreeze:200");
    }

    [Fact]
    public void Without_Playnite_open_the_overlay_stays_and_says_so()
    {
        Start(backToPlaynite: true);
        Host.Open();
        Step();
        Journal.Clear();

        Choose(OverlayItem.BackToPlaynite);

        Host.IsOpen.ShouldBeTrue();
        Journal.ShouldNotContain("surface:close");
        Surface.View!.ToString().ShouldContain("Overlay.BackToPlaynite.NotFound");
        Warned("Playnite").ShouldBeTrue();
    }
}

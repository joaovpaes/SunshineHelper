using Shouldly;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Overlay;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>"Back to Playnite" on the overlay's home screen (E19c-1, addendum of ADR 0021):
/// Playnite comes to the front and the game stays frozen until it is back.</summary>
public sealed class OverlayBackToPlayniteTests : OverlayHostTest
{
    private const int PlayniteWindow = 4000;

    [Fact]
    public void A_brings_Playnite_to_the_front_closes_the_overlay_and_keeps_the_game_frozen()
    {
        Start(playniteLauncher: true);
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

    // CE5 (ADR 0070): Windows is hidden again before Playnite comes back.
    [Fact]
    public void In_the_desktop_mode_it_ends_the_mode_first()
    {
        Start(playniteLauncher: true);
        Services.Live.StreamStarting("Sala", "tv-4k", curtain: true);
        Services.Live.DesktopOpened();
        Host.Open();
        Step();
        Show(Env.Start(100, "Playnite.FullscreenApp", Game.StartedAt.AddMinutes(-5)), PlayniteWindow);
        Journal.Clear();

        Choose(OverlayItem.BackToPlaynite);

        Journal.ShouldBe(["app:leave-desktop", "restore:4000", "focus:4000", "surface:close"]);
    }

    [Fact]
    public void Without_Playnite_open_the_overlay_stays_and_says_so()
    {
        Start(playniteLauncher: true);
        Host.Open();
        Step();
        Journal.Clear();

        Choose(OverlayItem.BackToPlaynite);

        Host.IsOpen.ShouldBeTrue();
        Journal.ShouldNotContain("surface:close");
        Surface.View!.ToString().ShouldContain("Overlay.BackToPlaynite.NotFound");
        Warned("Playnite").ShouldBeTrue();
    }

    [Fact]
    public void Playnite_is_found_among_the_other_windows()
    {
        Start(playniteLauncher: true);
        Show(Other, OtherWindow);
        Services.WindowList.Windows.Add(new DesktopWindow(5000, "Título", null, false, false));
        Show(Env.Start(100, "Playnite.FullscreenApp", Game.StartedAt.AddMinutes(-5)), PlayniteWindow);
        Host.Open();
        Step();
        Journal.Clear();

        Choose(OverlayItem.BackToPlaynite);

        Journal.ShouldBe(["restore:4000", "focus:4000", "surface:close"]);
    }

    [Fact]
    public void An_error_letting_Playnite_run_still_brings_it_to_the_front()
    {
        Start(playniteLauncher: true);
        Show(Env.Start(100, "Playnite.FullscreenApp", Game.StartedAt.AddMinutes(-5)), PlayniteWindow);
        Host.Open();
        Step();
        Services.PausedStore.ReadError = new InvalidOperationException("broken");

        Choose(OverlayItem.BackToPlaynite);

        Journal.ShouldContain("focus:4000");
        Host.IsOpen.ShouldBeFalse();
        Warned("could not resume the launcher: broken").ShouldBeTrue();
    }
}

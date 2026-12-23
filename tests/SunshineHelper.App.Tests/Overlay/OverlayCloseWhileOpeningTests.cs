using Shouldly;
using SunshineHelper.Application.Diagnostics;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>The overlay is closed before the game finished freezing (REF1): the game is not left frozen (P2).
/// The pause service hands its lock over on another thread, so these tests wait for the log line written after
/// everything they look at, never for a fixed time.</summary>
public sealed class OverlayCloseWhileOpeningTests : OverlayHostTest
{
    private static readonly TimeSpan _patience = TimeSpan.FromSeconds(60);

    private Task WaitForAsync(string line) =>
        Services.Lines.WaitForAsync(DiagnosticLevel.Info, line).WaitAsync(_patience, TestContext.Current.CancellationToken);

    [Fact]
    public async Task Before_the_window_shows_the_game_runs_again_and_no_window_shows()
    {
        Start();
        var hold = Services.PausedStore.Hold = new TaskCompletionSource();
        Host.Open();
        Host.IsOpen.ShouldBeTrue();

        Host.Close();
        hold.SetResult();
        await WaitForAsync("closed before it was shown");

        Host.IsOpen.ShouldBeFalse();
        Services.Pause.IsPaused.ShouldBeFalse();
        Journal.ShouldBe(["read:game-front", "unlock-key", "freeze:200", "unfreeze:200"]);
    }

    [Fact]
    public async Task With_the_window_on_screen_and_the_pause_late_the_game_runs_again()
    {
        Start();
        var hold = Services.PausedStore.Hold = new TaskCompletionSource();
        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(300));
        Journal.ShouldContain("surface:open:focus");

        Host.Close();
        hold.SetResult();
        await WaitForAsync("gave the focus back to the game");

        Services.Pause.IsPaused.ShouldBeFalse();
        Journal.IndexOf("unfreeze:200").ShouldBeGreaterThan(Journal.IndexOf("freeze:200"));
        Journal[^1].ShouldBe("focus:2000");
    }
}

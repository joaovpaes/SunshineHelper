using Shouldly;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>D-OVERLAY-PRIMEIRA-ABERTURA: the window is built once ahead of the first opening.</summary>
public sealed class OverlayWarmUpTests : OverlayHostTest
{
    [Fact]
    public void Warm_up_builds_the_window_without_showing_it()
    {
        Start();

        Host.WarmUp();

        Journal.ShouldBe(["surface:prepare", "surface:close"]);
        Surface.Model.ShouldNotBeNull();
        Host.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void Warm_up_runs_once()
    {
        Start();
        Host.WarmUp();
        Journal.Clear();

        Host.WarmUp();

        Journal.ShouldBeEmpty();
    }

    [Fact]
    public void Warm_up_does_nothing_with_the_overlay_open()
    {
        OpenReady();

        Host.WarmUp();

        Journal.ShouldBeEmpty();
    }
}

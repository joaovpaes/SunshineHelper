using Shouldly;
using SunshineHelper.Application.Controller;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>The "RTSS is closed" row of the home screen (E27b): only while
/// the profile in use caps the frame rate.</summary>
public sealed class OverlayRtssTests : OverlayHostTest
{
    [Theory]
    [InlineData(0, RtssWarning.CanOpen, RtssWarning.None)]
    [InlineData(60, RtssWarning.None, RtssWarning.None)]
    [InlineData(60, RtssWarning.CanOpen, RtssWarning.CanOpen)]
    [InlineData(60, RtssWarning.CannotOpen, RtssWarning.CannotOpen)]
    public void The_row_depends_on_the_cap_and_rtss(int? cap, RtssWarning rtss, RtssWarning expected)
    {
        Start(fpsLimit: cap);
        Services.Rtss = rtss;
        Host.Open();
        Step();

        Surface.Model!.Rtss.ShouldBe(expected);
    }
}

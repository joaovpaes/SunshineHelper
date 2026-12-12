using Shouldly;
using SunshineHelper.Application.Controller;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>The "RTSS is closed" row of the home screen (E27b): behind the release switch, only while
/// the profile in use caps the frame rate.</summary>
public sealed class OverlayRtssTests : OverlayHostTest
{
    [Theory]
    [InlineData(false, 60, RtssWarning.CanOpen, RtssWarning.None)]
    [InlineData(true, null, RtssWarning.CanOpen, RtssWarning.None)]
    [InlineData(true, 0, RtssWarning.CanOpen, RtssWarning.None)]
    [InlineData(true, 60, RtssWarning.None, RtssWarning.None)]
    [InlineData(true, 60, RtssWarning.CanOpen, RtssWarning.CanOpen)]
    [InlineData(true, 60, RtssWarning.CannotOpen, RtssWarning.CannotOpen)]
    public void The_row_depends_on_the_switch_the_cap_and_rtss(bool on, int? cap, RtssWarning rtss, RtssWarning expected)
    {
        Start(rtssWarning: on, fpsLimit: cap);
        Services.Rtss = rtss;
        Host.Open();
        Step();

        Surface.Model!.Rtss.ShouldBe(expected);
    }
}

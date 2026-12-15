using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>The RTSS telemetry row, first on the Shortcuts screen (I32): behind the release switch and only while a stream session
/// is on (its snapshot puts the statistics back at the end).</summary>
public sealed class OverlayRtssOsdTests : OverlayHostTest
{
    [Theory]
    [InlineData(false, true, true, false, null)]
    [InlineData(true, false, true, true, null)]
    [InlineData(true, true, null, true, null)]
    [InlineData(true, true, true, true, true)]
    [InlineData(true, true, false, true, false)]
    public void The_row_depends_on_the_switch_the_session_and_rtss(bool on, bool session, bool? osd, bool shown, bool? state)
    {
        Start(rtssOsd: on);
        if (!session)
        {
            SessionStore.Content = null;
        }

        Services.RtssOsd = osd;
        Host.Open();
        Step();

        Surface.Model!.Shortcuts!.HasRtssOsd.ShouldBe(shown);
        Surface.Model!.RtssOsd.ShouldBe(state);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_flips_the_statistics_and_the_row_says_so(bool before)
    {
        Start(rtssOsd: true);
        Services.RtssOsd = before;
        Host.Open();
        Step();

        GoTo(OverlayScreen.Shortcuts);
        Press(GamepadButtons.A);
        Step();

        Journal.ShouldContain("app:rtss-osd " + (before ? "off" : "on"));
        Surface.Model!.RtssOsd.ShouldBe(!before);
        Logged("rtss-osd: statistics " + (before ? "off" : "on") + " from the overlay").ShouldBeTrue();
    }

    [Fact]
    public void Rtss_that_does_not_take_it_is_a_warning()
    {
        Start(rtssOsd: true);
        Services.RtssOsd = true;
        Services.RtssOsdAccepts = false;
        Host.Open();
        Step();

        GoTo(OverlayScreen.Shortcuts);
        Press(GamepadButtons.A);
        Step();

        Surface.Model!.RtssOsd.ShouldBe(true);
        Warned("rtss-osd: RTSS did not take the change from the overlay").ShouldBeTrue();
    }
}

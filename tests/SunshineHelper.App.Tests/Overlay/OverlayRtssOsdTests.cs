using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>The Resources rows of the "Settings and features" tab (I41b): RTSS telemetry (I32) and the mouse pointer,
/// each behind its release switch and only while a stream session is on (its snapshot puts them back at the end).</summary>
public sealed class OverlayRtssOsdTests : OverlayHostTest
{
    [Theory]
    [InlineData(false, true, true, false, null)]
    [InlineData(true, false, true, false, null)]
    [InlineData(true, true, null, true, null)]
    [InlineData(true, true, true, true, true)]
    [InlineData(true, true, false, true, false)]
    public void The_rtss_row_depends_on_the_switch_the_session_and_rtss(bool on, bool session, bool? osd, bool shown, bool? state)
    {
        Start(rtssOsd: on);
        if (!session)
        {
            SessionStore.Content = null;
        }

        Services.RtssOsd = osd;
        Host.Open();
        Step();

        (Surface.Model!.Adjust?.Has(AdjustField.RtssOsd) ?? false).ShouldBe(shown);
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

        GoToRow(AdjustField.RtssOsd);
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

        GoToRow(AdjustField.RtssOsd);
        Press(GamepadButtons.A);
        Step();

        Surface.Model!.RtssOsd.ShouldBe(true);
        Warned("rtss-osd: RTSS did not take the change from the overlay").ShouldBeTrue();
    }

    [Theory]
    [InlineData(false, true, true, false, null)]
    [InlineData(true, false, true, false, null)]
    [InlineData(true, true, null, true, null)]
    [InlineData(true, true, true, true, true)]
    public void The_mouse_row_depends_on_the_switch_and_the_session(bool on, bool session, bool? hidden, bool shown, bool? state)
    {
        Start(hideCursor: on);
        if (!session)
        {
            SessionStore.Content = null;
        }

        Services.CursorHidden = hidden;
        Host.Open();
        Step();

        (Surface.Model!.Adjust?.Has(AdjustField.Mouse) ?? false).ShouldBe(shown);
        Surface.Model!.CursorHidden.ShouldBe(state);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_shows_or_hides_the_mouse_and_the_row_says_so(bool before)
    {
        Start(hideCursor: true);
        Services.CursorHidden = before;
        Host.Open();
        Step();

        GoToRow(AdjustField.Mouse);
        Press(GamepadButtons.A);
        Step();

        Journal.ShouldContain("app:cursor " + (before ? "show" : "hide"));
        Surface.Model!.CursorHidden.ShouldBe(!before);
        Logged("cursor: " + (before ? "shown" : "hidden") + " from the overlay").ShouldBeTrue();
    }

    [Fact]
    public void Windows_that_does_not_take_it_is_a_warning()
    {
        Start(hideCursor: true);
        Services.CursorHidden = true;
        Services.CursorAccepts = false;
        Host.Open();
        Step();

        GoToRow(AdjustField.Mouse);
        Press(GamepadButtons.A);
        Step();

        Surface.Model!.CursorHidden.ShouldBe(true);
        Warned("cursor: Windows did not take the change from the overlay").ShouldBeTrue();
    }

    private void GoToRow(AdjustField row)
    {
        GoTo(OverlayScreen.Adjust);
        for (int i = 0; i < 5 && Surface.Model!.Adjust!.Selected != row; i++)
        {
            Press(GamepadButtons.DPadDown);
        }

        Surface.Model!.Adjust!.Selected.ShouldBe(row);
    }
}

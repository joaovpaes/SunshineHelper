using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using Xunit;

namespace SunshineHelper.Application.Tests.Overlay;

/// <summary>The "RTSS is closed" row of the home screen (E27b).</summary>
public sealed class OverlayModelRtssTests
{
    private static OverlayModel Model()
    {
        var model = new OverlayModel();
        model.ConfigureBackToPlaynite();
        return model;
    }

    [Fact]
    public void Without_a_warning_there_is_no_row()
    {
        OverlayModel model = Model();

        model.IsVisible(OverlayItem.OpenRtss).ShouldBeFalse();
        model.IsAvailable(OverlayItem.OpenRtss).ShouldBeFalse();
    }

    [Fact]
    public void The_warning_does_not_take_the_focus()
    {
        OverlayModel model = Model();

        model.ShowRtss(RtssWarning.CanOpen);

        model.Selected.ShouldBe(OverlayItem.BackToPlaynite);
        model.IsVisible(OverlayItem.OpenRtss).ShouldBeTrue();
    }

    [Fact]
    public void Up_reaches_the_warning_and_A_asks_to_open()
    {
        OverlayModel model = Model();
        model.ShowRtss(RtssWarning.CanOpen);

        model.Handle(NavInput.Up);

        model.Selected.ShouldBe(OverlayItem.OpenRtss);
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.OpenRtss);
    }

    [Fact]
    public void Without_the_task_the_row_is_shown_but_cannot_be_selected()
    {
        OverlayModel model = Model();
        model.ShowRtss(RtssWarning.CannotOpen);

        model.Handle(NavInput.Up);

        model.IsVisible(OverlayItem.OpenRtss).ShouldBeTrue();
        model.Selected.ShouldBe(OverlayItem.BackToPlaynite);
    }

    [Fact]
    public void The_focus_leaves_the_row_when_it_goes_away()
    {
        OverlayModel model = Model();
        model.ShowRtss(RtssWarning.CanOpen);
        model.Handle(NavInput.Up);

        model.ShowRtss(RtssWarning.None);

        model.Selected.ShouldBe(OverlayItem.BackToPlaynite);
    }
}

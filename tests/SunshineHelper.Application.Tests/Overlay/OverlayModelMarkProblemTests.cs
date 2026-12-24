using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using Xunit;

namespace SunshineHelper.Application.Tests.Overlay;

/// <summary>"Mark problem" on the Problem tab (T3b, ADR 0037): the row is only there when the switch is on.</summary>
public class OverlayModelMarkProblemTests
{
    private static OverlayModel Configured()
    {
        var model = new OverlayModel();
        model.ConfigurePackage();
        model.ConfigureMarkProblem();
        return model;
    }

    [Fact]
    public void The_row_is_hidden_and_unavailable_until_configured()
    {
        var model = new OverlayModel();
        model.ConfigurePackage();

        model.IsVisible(OverlayItem.MarkProblem).ShouldBeFalse();
        model.IsAvailable(OverlayItem.MarkProblem).ShouldBeFalse();
        OverlayTabs.Go(model, OverlayScreen.Problem);
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Down);
        model.Selected.ShouldBe(OverlayItem.Package);
    }

    [Fact]
    public void The_tab_is_the_last_one_and_RB_stops_there()
    {
        var model = Configured();

        OverlayTabs.Go(model, OverlayScreen.Problem);
        model.Handle(NavInput.NextTab);
        model.Screen.ShouldBe(OverlayScreen.Problem);
    }

    [Fact]
    public void A_on_the_row_asks_to_mark_and_the_overlay_keeps_answering()
    {
        var model = Configured();
        OverlayTabs.Go(model, OverlayScreen.Problem);
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Down);

        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.MarkProblem);

        model.IsBusy.ShouldBeFalse();
        model.Screen.ShouldBe(OverlayScreen.Problem);
    }

    [Fact]
    public void B_on_the_tab_goes_back_to_the_home_screen()
    {
        var model = Configured();
        OverlayTabs.Go(model, OverlayScreen.Problem);

        model.Handle(NavInput.Back).ShouldBe(OverlayRequest.None);

        model.Screen.ShouldBe(OverlayScreen.Home);
    }

    [Fact]
    public void The_row_keeps_working_after_a_restore()
    {
        var model = Configured();

        model.MarkRestored();

        model.IsAvailable(OverlayItem.MarkProblem).ShouldBeTrue();
    }
}

using Shouldly;
using SunshineHelper.Application.Controller;
using Xunit;

namespace SunshineHelper.Application.Tests.Controller;

/// <summary>The "Mark problem" entry of the overlay (T3b, ADR 0037): only there when the switch is on.</summary>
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
    public void The_entry_is_hidden_and_unavailable_until_configured()
    {
        var model = new OverlayModel();
        model.ConfigurePackage();

        model.IsAvailable(OverlayItem.MarkProblem).ShouldBeFalse();
        model.IsVisible(OverlayItem.MarkProblem).ShouldBeFalse();
        model.IsVisible(OverlayItem.Package).ShouldBeTrue();
    }

    [Fact]
    public void The_entry_sits_between_the_package_and_restore()
    {
        var model = Configured();

        model.IsVisible(OverlayItem.MarkProblem).ShouldBeTrue();
        model.Selected.ShouldBe(OverlayItem.Package);
        model.Handle(NavInput.Down);
        model.Selected.ShouldBe(OverlayItem.MarkProblem);
        model.Handle(NavInput.Down);
        model.Selected.ShouldBe(OverlayItem.Restore);
    }

    [Fact]
    public void A_asks_to_mark_and_the_overlay_keeps_answering()
    {
        var model = Configured();
        model.Handle(NavInput.Down);

        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.MarkProblem);

        model.IsBusy.ShouldBeFalse();
        model.Screen.ShouldBe(OverlayScreen.Home);
    }

    [Fact]
    public void The_entry_keeps_working_after_a_restore()
    {
        var model = Configured();

        model.MarkRestored();

        model.IsAvailable(OverlayItem.MarkProblem).ShouldBeTrue();
    }
}

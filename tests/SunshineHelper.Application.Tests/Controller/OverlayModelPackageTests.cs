using Shouldly;
using SunshineHelper.Application.Controller;
using Xunit;

namespace SunshineHelper.Application.Tests.Controller;

/// <summary>The "diagnostic package" entry of the overlay (ADR 0038).</summary>
public class OverlayModelPackageTests
{
    private static OverlayModel Configured()
    {
        var model = new OverlayModel();
        model.ConfigurePackage();
        return model;
    }

    [Fact]
    public void The_entry_works_only_once_configured_and_sits_under_restore()
    {
        new OverlayModel().IsAvailable(OverlayItem.Package).ShouldBeFalse();

        var model = Configured();

        model.IsAvailable(OverlayItem.Package).ShouldBeTrue();
        model.Selected.ShouldBe(OverlayItem.Restore);
        model.Handle(NavInput.Down);
        model.Selected.ShouldBe(OverlayItem.Package);
    }

    [Fact]
    public void A_asks_for_the_package_and_the_overlay_keeps_answering()
    {
        var model = Configured();
        model.Handle(NavInput.Down);

        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.CreatePackage);

        model.IsBusy.ShouldBeFalse();
        model.Screen.ShouldBe(OverlayScreen.Home);
        model.Handle(NavInput.Back).ShouldBe(OverlayRequest.Close);
    }

    [Fact]
    public void The_entry_keeps_working_after_a_restore()
    {
        var model = Configured();

        model.MarkRestored();

        model.IsAvailable(OverlayItem.Package).ShouldBeTrue();
    }
}

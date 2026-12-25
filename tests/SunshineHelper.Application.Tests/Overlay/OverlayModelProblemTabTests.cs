using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using Xunit;

namespace SunshineHelper.Application.Tests.Overlay;

/// <summary>Restore and the diagnostic package live on the Problem tab (I30, addendum of
/// docs/adr/0015-overlay-pelo-controle.md).</summary>
public class OverlayModelProblemTabTests
{
    private static OverlayModel OnTheTab()
    {
        var model = new OverlayModel();
        model.ConfigurePackage();
        model.ConfigureBackToPlaynite();
        OverlayTabs.Go(model, OverlayScreen.Problem);
        return model;
    }

    [Fact]
    public void The_home_screen_no_longer_has_restore_or_the_package()
    {
        OverlayModel.ItemsOf(OverlayScreen.Home).ShouldNotContain(OverlayItem.Restore);
        OverlayModel.ItemsOf(OverlayScreen.Home).ShouldNotContain(OverlayItem.Package);
        OverlayModel.ItemsOf(OverlayScreen.Problem).ShouldBe([OverlayItem.Restore, OverlayItem.DesktopMode, OverlayItem.Package, OverlayItem.MarkProblem]);
    }

    [Fact]
    public void The_tab_is_there_without_any_switch_and_opens_on_restore()
    {
        var model = OnTheTab();

        model.Selected.ShouldBe(OverlayItem.Restore);
        model.Handle(NavInput.Down);
        model.Selected.ShouldBe(OverlayItem.Package);
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.CreatePackage);
    }

    [Fact]
    public void Going_back_home_selects_a_home_action()
    {
        var model = OnTheTab();

        model.Handle(NavInput.Back);

        model.Selected.ShouldBe(OverlayItem.BackToPlaynite);
    }

    [Fact]
    public void Restoring_stays_on_the_tab_and_moves_the_focus_to_the_package()
    {
        var model = OnTheTab();
        model.Handle(NavInput.Confirm);
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.RestoreNow);

        model.MarkRestored();

        model.Screen.ShouldBe(OverlayScreen.Problem);
        model.Selected.ShouldBe(OverlayItem.Package);
    }

    [Fact]
    public void The_question_holds_the_tabs()
    {
        var model = OnTheTab();
        model.Handle(NavInput.Confirm);

        model.Handle(NavInput.PrevTab);

        model.Screen.ShouldBe(OverlayScreen.Problem);
        model.Confirming.ShouldBeTrue();
    }
}

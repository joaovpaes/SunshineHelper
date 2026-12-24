using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Overlay;

public class OverlayModelShortcutsTests
{
    private static OverlayModel WithShortcuts()
    {
        var model = new OverlayModel();
        model.ConfigureShortcuts(new ShortcutsModel(ShortcutsSettings.FactoryDefaults));
        return model;
    }

    private static void OpenShortcuts(OverlayModel model)
    {
        OverlayTabs.Go(model, OverlayScreen.Shortcuts);
    }

    [Fact]
    public void Shortcuts_is_not_available_until_configured()
    {
        new OverlayModel().IsAvailable(OverlayScreen.Shortcuts).ShouldBeFalse();
    }

    [Fact]
    public void Configuring_makes_the_tab_available()
    {
        var model = WithShortcuts();

        model.IsAvailable(OverlayScreen.Shortcuts).ShouldBeTrue();
        model.Selected.ShouldBeNull();
    }

    [Fact]
    public void RB_opens_the_screen_and_B_goes_back_home()
    {
        var model = WithShortcuts();

        OpenShortcuts(model);
        model.Screen.ShouldBe(OverlayScreen.Shortcuts);

        model.Handle(NavInput.Back).ShouldBe(OverlayRequest.None);
        model.Screen.ShouldBe(OverlayScreen.Home);
    }

    [Fact]
    public void A_on_a_shortcut_asks_to_send_it()
    {
        var model = WithShortcuts();
        OpenShortcuts(model);
        model.Handle(NavInput.Down);

        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.SendShortcut);

        model.PendingShortcut.ShouldNotBeNull();
        model.PendingShortcut.Id.ShouldBe("switchWindow");
    }

    [Fact]
    public void The_next_press_clears_the_pending_shortcut()
    {
        var model = WithShortcuts();
        OpenShortcuts(model);
        model.Handle(NavInput.Confirm);

        model.Handle(NavInput.Down);

        model.PendingShortcut.ShouldBeNull();
    }

    [Fact]
    public void An_empty_list_sends_nothing()
    {
        var model = new OverlayModel();
        model.ConfigureShortcuts(new ShortcutsModel([]));
        OpenShortcuts(model);

        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.None);

        model.PendingShortcut.ShouldBeNull();
    }

    [Fact]
    public void Shortcuts_keep_working_after_a_restore()
    {
        var model = WithShortcuts();

        model.MarkRestored();

        model.IsAvailable(OverlayScreen.Shortcuts).ShouldBeTrue();
        model.IsAvailable(OverlayItem.Restore).ShouldBeFalse();
        model.Selected.ShouldBeNull();
    }

    [Fact]
    public void Clearing_the_list_removes_the_entry()
    {
        var model = WithShortcuts();

        model.ConfigureShortcuts(null);

        model.IsAvailable(OverlayScreen.Shortcuts).ShouldBeFalse();
        model.Selected.ShouldBeNull();
    }

    [Fact]
    public void B_on_the_shortcut_screen_does_not_close_the_overlay()
    {
        var model = WithShortcuts();
        OpenShortcuts(model);

        model.Handle(NavInput.Back).ShouldNotBe(OverlayRequest.Close);
    }
}

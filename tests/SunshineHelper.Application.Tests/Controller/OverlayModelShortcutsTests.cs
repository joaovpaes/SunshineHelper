using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Controller;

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
        model.Selected.ShouldBe(OverlayItem.Shortcuts);
        model.Handle(NavInput.Confirm);
    }

    [Fact]
    public void Shortcuts_is_not_available_until_configured()
    {
        new OverlayModel().IsAvailable(OverlayItem.Shortcuts).ShouldBeFalse();
    }

    [Fact]
    public void Configuring_makes_it_available_and_selected()
    {
        var model = WithShortcuts();

        model.IsAvailable(OverlayItem.Shortcuts).ShouldBeTrue();
        model.Selected.ShouldBe(OverlayItem.Shortcuts);
    }

    [Fact]
    public void A_on_the_entry_opens_the_screen_and_B_goes_back_home()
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

        model.IsAvailable(OverlayItem.Shortcuts).ShouldBeTrue();
        model.IsAvailable(OverlayItem.Restore).ShouldBeFalse();
        model.Selected.ShouldBe(OverlayItem.Shortcuts);
    }

    [Fact]
    public void Clearing_the_list_removes_the_entry()
    {
        var model = WithShortcuts();

        model.ConfigureShortcuts(null);

        model.IsAvailable(OverlayItem.Shortcuts).ShouldBeFalse();
        model.Selected.ShouldBe(OverlayItem.Restore);
    }

    [Fact]
    public void B_on_the_shortcut_screen_does_not_close_the_overlay()
    {
        var model = WithShortcuts();
        OpenShortcuts(model);

        model.Handle(NavInput.Back).ShouldNotBe(OverlayRequest.Close);
    }
}

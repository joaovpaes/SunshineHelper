using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Controller;

/// <summary>The RTSS telemetry row (I32): first row of the Shortcuts screen, greyed out while RTSS is closed, A shows
/// or hides the statistics.</summary>
public sealed class OverlayModelRtssOsdTests
{
    private static OverlayModel Model(bool on = true)
    {
        var model = new OverlayModel();
        model.ConfigureShortcuts(new ShortcutsModel(ShortcutsSettings.FactoryDefaults));
        if (on)
        {
            model.ConfigureRtssOsd();
        }

        return model;
    }

    private static ShortcutsModel OnShortcuts(OverlayModel model)
    {
        OverlayTabs.Go(model, OverlayScreen.Shortcuts);
        return model.Shortcuts!;
    }

    [Fact]
    public void Without_the_switch_there_is_no_row_and_the_shortcuts_are_as_before()
    {
        OverlayModel model = Model(on: false);
        model.ShowRtssOsd(true);
        ShortcutsModel shortcuts = OnShortcuts(model);

        shortcuts.HasRtssOsd.ShouldBeFalse();
        shortcuts.SelectedIndex.ShouldBe(0);
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.SendShortcut);
        model.PendingShortcut.ShouldBe(ShortcutsSettings.FactoryDefaults[0]);
    }

    [Fact]
    public void The_home_screen_has_no_row_for_it()
    {
        OverlayModel.ItemsOf(OverlayScreen.Home).ShouldBe([OverlayItem.OpenRtss, OverlayItem.BackToPlaynite, OverlayItem.CloseGame]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Open_rtss_puts_the_selection_on_the_row_and_A_asks_to_toggle(bool visible)
    {
        OverlayModel model = Model();
        model.ShowRtssOsd(visible);
        ShortcutsModel shortcuts = OnShortcuts(model);

        shortcuts.OnRtssOsd.ShouldBeTrue();
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.ToggleRtssOsd);
    }

    [Fact]
    public void With_rtss_closed_the_row_is_greyed_out_and_cannot_be_reached()
    {
        OverlayModel model = Model();
        model.ShowRtssOsd(null);
        ShortcutsModel shortcuts = OnShortcuts(model);

        shortcuts.HasRtssOsd.ShouldBeTrue();
        shortcuts.RtssOsdAvailable.ShouldBeFalse();
        shortcuts.SelectedIndex.ShouldBe(1);
        model.Handle(NavInput.Up);
        shortcuts.SelectedIndex.ShouldBe(1);
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.SendShortcut);
        model.PendingShortcut.ShouldBe(ShortcutsSettings.FactoryDefaults[0]);
    }

    [Fact]
    public void The_shortcuts_follow_the_row()
    {
        OverlayModel model = Model();
        model.ShowRtssOsd(true);
        ShortcutsModel shortcuts = OnShortcuts(model);

        for (int i = 0; i < 10; i++)
        {
            model.Handle(NavInput.Down);
        }

        shortcuts.SelectedIndex.ShouldBe(ShortcutsSettings.FactoryDefaults.Count);
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.SendShortcut);
        model.PendingShortcut.ShouldBe(ShortcutsSettings.FactoryDefaults[^1]);
    }

    [Fact]
    public void A_row_coming_available_does_not_take_a_selection_the_person_moved()
    {
        OverlayModel model = Model();
        model.ShowRtssOsd(null);
        ShortcutsModel shortcuts = OnShortcuts(model);
        model.Handle(NavInput.Down);

        model.ShowRtssOsd(true);

        shortcuts.SelectedIndex.ShouldBe(2);
    }

    [Fact]
    public void The_selection_leaves_the_row_when_rtss_closes()
    {
        OverlayModel model = Model();
        model.ShowRtssOsd(true);
        ShortcutsModel shortcuts = OnShortcuts(model);

        model.ShowRtssOsd(null);

        shortcuts.SelectedIndex.ShouldBe(1);
    }

    [Fact]
    public void After_a_restore_nothing_would_undo_it_so_the_row_is_greyed_out()
    {
        OverlayModel model = Model();
        model.ShowRtssOsd(true);

        model.MarkRestored();
        model.ShowRtssOsd(true);

        model.Shortcuts!.RtssOsdAvailable.ShouldBeFalse();
    }
}

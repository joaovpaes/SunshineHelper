using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Overlay;

/// <summary>The Resources part of the "Settings and features" tab (I41b, docs/adr/0066-ocultar-o-mouse-na-transmissao.md):
/// RTSS telemetry (I32, moved out of Shortcuts) and the mouse pointer, under the three Screen rows. A switches them at
/// once; the arrows, X and Y stay for the Screen rows.</summary>
public sealed class OverlayModelRtssOsdTests
{
    private static readonly ClientRequest _client = new() { Name = "Phone" };

    private static readonly ClientProfile _profile = new()
    {
        Id = "a",
        Name = "a",
        Display = new DisplayProfileSettings
        {
            Resolution = new ProfileValue<Resolution> { Mode = ProfileValueMode.Fixed, FixedValue = new Resolution(1920, 1080) },
            Hdr = new ProfileValue<bool> { Mode = ProfileValueMode.Leave },
            FpsLimit = new ProfileValue<int> { Mode = ProfileValueMode.Leave },
        },
    };

    private static OverlayModel Model(bool rtss = true, bool mouse = true)
    {
        var model = new OverlayModel();
        model.ConfigureShortcuts(new ShortcutsModel(ShortcutsSettings.FactoryDefaults));
        if (rtss)
        {
            model.ConfigureRtssOsd();
        }

        if (mouse)
        {
            model.ConfigureMouse();
        }

        // The session data comes after the switches, as when the overlay opens.
        model.Configure(
            new ProfilesModel([_profile], _client, "a", "a"),
            new AdjustModel(ActiveEnvironment.FromProfile(_profile, _client), [_profile], _client, []));
        return model;
    }

    private static AdjustModel OnAdjust(OverlayModel model)
    {
        OverlayTabs.Go(model, OverlayScreen.Adjust);
        return model.Adjust!;
    }

    private static void Down(OverlayModel model, int times)
    {
        for (int i = 0; i < times; i++)
        {
            model.Handle(NavInput.Down);
        }
    }

    [Fact]
    public void Without_the_switches_the_tab_has_only_the_screen_rows()
    {
        OverlayModel model = Model(rtss: false, mouse: false);
        model.ShowRtssOsd(true);
        model.ShowCursor(true);
        AdjustModel adjust = OnAdjust(model);

        Down(model, 10);

        adjust.Selected.ShouldBe(AdjustField.FpsLimit);
        adjust.Has(AdjustField.RtssOsd).ShouldBeFalse();
        adjust.Has(AdjustField.Mouse).ShouldBeFalse();
    }

    [Fact]
    public void The_shortcuts_tab_has_only_the_shortcuts()
    {
        OverlayModel model = Model();
        model.ShowRtssOsd(true);
        OverlayTabs.Go(model, OverlayScreen.Shortcuts);

        model.Shortcuts!.SelectedIndex.ShouldBe(0);
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.SendShortcut);
        model.PendingShortcut.ShouldBe(ShortcutsSettings.FactoryDefaults[0]);
    }

    [Fact]
    public void The_tab_opens_on_resolution_and_the_resources_come_after_the_screen_rows()
    {
        OverlayModel model = Model();
        model.ShowRtssOsd(false);
        model.ShowCursor(true);
        AdjustModel adjust = OnAdjust(model);

        adjust.Selected.ShouldBe(AdjustField.Resolution);
        Down(model, 3);
        adjust.Selected.ShouldBe(AdjustField.RtssOsd);
        Down(model, 1);
        adjust.Selected.ShouldBe(AdjustField.Mouse);
        Down(model, 1);
        adjust.Selected.ShouldBe(AdjustField.Mouse);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_on_the_rtss_row_asks_to_toggle(bool visible)
    {
        OverlayModel model = Model();
        model.ShowRtssOsd(visible);
        model.ShowCursor(true);
        OnAdjust(model);
        Down(model, 3);

        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.ToggleRtssOsd);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_on_the_mouse_row_asks_to_toggle(bool hidden)
    {
        OverlayModel model = Model();
        model.ShowRtssOsd(true);
        model.ShowCursor(hidden);
        OnAdjust(model);
        Down(model, 4);

        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.ToggleMouse);
        model.CursorHidden.ShouldBe(hidden);
    }

    [Fact]
    public void A_greyed_out_row_cannot_be_reached()
    {
        OverlayModel model = Model();
        model.ShowRtssOsd(null);
        model.ShowCursor(true);
        AdjustModel adjust = OnAdjust(model);

        Down(model, 3);

        adjust.Selected.ShouldBe(AdjustField.Mouse);
        adjust.IsAvailable(AdjustField.RtssOsd).ShouldBeFalse();
        model.Handle(NavInput.Up);
        adjust.Selected.ShouldBe(AdjustField.FpsLimit);
    }

    [Fact]
    public void The_selection_leaves_a_row_that_greys_out()
    {
        OverlayModel model = Model();
        model.ShowRtssOsd(true);
        model.ShowCursor(true);
        AdjustModel adjust = OnAdjust(model);
        Down(model, 4);

        model.ShowCursor(null);

        adjust.Selected.ShouldBe(AdjustField.FpsLimit);
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.None);
    }

    [Fact]
    public void Arrows_x_and_y_do_nothing_on_a_resource_row_and_a_pending_change_waits()
    {
        OverlayModel model = Model();
        model.ShowRtssOsd(true);
        model.ShowCursor(true);
        AdjustModel adjust = OnAdjust(model);
        model.Handle(NavInput.Left);
        adjust.HasPending.ShouldBeTrue();
        Down(model, 4);

        model.Handle(NavInput.Left).ShouldBe(OverlayRequest.None);
        model.Handle(NavInput.X).ShouldBe(OverlayRequest.None);
        model.Handle(NavInput.Y).ShouldBe(OverlayRequest.None);
        adjust.TakeRefusal().ShouldBe(AdjustSaveBlock.None);
        adjust.HasPending.ShouldBeTrue();

        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.ToggleMouse);
        adjust.HasPending.ShouldBeTrue();
    }

    [Fact]
    public void The_home_screen_has_no_row_for_them()
    {
        OverlayModel.ItemsOf(OverlayScreen.Home).ShouldBe([OverlayItem.OpenRtss, OverlayItem.BackToPlaynite, OverlayItem.CloseGame, OverlayItem.EndSession]);
    }

    [Fact]
    public void After_a_restore_nothing_would_undo_them_so_the_rows_are_greyed_out()
    {
        OverlayModel model = Model();
        model.ShowRtssOsd(true);
        model.ShowCursor(true);

        model.MarkRestored();
        model.ShowRtssOsd(true);
        model.ShowCursor(true);

        model.Adjust!.IsAvailable(AdjustField.RtssOsd).ShouldBeFalse();
        model.Adjust!.IsAvailable(AdjustField.Mouse).ShouldBeFalse();
    }
}

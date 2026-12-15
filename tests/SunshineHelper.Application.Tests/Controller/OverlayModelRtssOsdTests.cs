using Shouldly;
using SunshineHelper.Application.Controller;
using Xunit;

namespace SunshineHelper.Application.Tests.Controller;

/// <summary>The RTSS statistics row of the home screen (I32): under "Close the game", greyed out while RTSS is
/// closed, A shows or hides the statistics.</summary>
public sealed class OverlayModelRtssOsdTests
{
    private static OverlayModel Model()
    {
        var model = new OverlayModel();
        model.ConfigureCloseGame();
        model.ConfigureRtssOsd();
        return model;
    }

    [Fact]
    public void Without_the_switch_there_is_no_row()
    {
        var model = new OverlayModel();
        model.ConfigureCloseGame();
        model.ShowRtssOsd(true);

        model.IsVisible(OverlayItem.RtssOsd).ShouldBeFalse();
        model.IsAvailable(OverlayItem.RtssOsd).ShouldBeFalse();
    }

    [Fact]
    public void The_row_comes_right_after_close_the_game()
    {
        var home = OverlayModel.ItemsOf(OverlayScreen.Home).ToList();

        home.IndexOf(OverlayItem.RtssOsd).ShouldBe(home.IndexOf(OverlayItem.CloseGame) + 1);
    }

    [Fact]
    public void With_rtss_closed_the_row_is_shown_greyed_out()
    {
        OverlayModel model = Model();

        model.Handle(NavInput.Down);

        model.IsVisible(OverlayItem.RtssOsd).ShouldBeTrue();
        model.IsAvailable(OverlayItem.RtssOsd).ShouldBeFalse();
        model.Selected.ShouldBe(OverlayItem.CloseGame);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_asks_to_toggle_whatever_the_state(bool visible)
    {
        OverlayModel model = Model();
        model.ShowRtssOsd(visible);

        model.Handle(NavInput.Down);

        model.Selected.ShouldBe(OverlayItem.RtssOsd);
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.ToggleRtssOsd);
    }

    [Fact]
    public void The_state_does_not_take_the_focus()
    {
        OverlayModel model = Model();

        model.ShowRtssOsd(true);

        model.Selected.ShouldBe(OverlayItem.CloseGame);
    }

    [Fact]
    public void The_focus_leaves_the_row_when_rtss_closes()
    {
        OverlayModel model = Model();
        model.ShowRtssOsd(true);
        model.Handle(NavInput.Down);

        model.ShowRtssOsd(null);

        model.Selected.ShouldBe(OverlayItem.CloseGame);
    }

    [Fact]
    public void After_a_restore_nothing_would_undo_it_so_the_row_is_greyed_out()
    {
        OverlayModel model = Model();
        model.ShowRtssOsd(true);

        model.MarkRestored();

        model.IsAvailable(OverlayItem.RtssOsd).ShouldBeFalse();
    }
}

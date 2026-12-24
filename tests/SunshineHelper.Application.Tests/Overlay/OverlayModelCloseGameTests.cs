using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using Xunit;

namespace SunshineHelper.Application.Tests.Overlay;

/// <summary>"Close the game" on the overlay's home screen (E19c-2): only with the release switch on,
/// and always after a question.</summary>
public class OverlayModelCloseGameTests
{
    private static OverlayModel Configured()
    {
        var model = new OverlayModel();
        model.ConfigurePackage();
        model.ConfigureCloseGame();
        return model;
    }

    [Fact]
    public void Without_the_switch_the_entry_stays_unavailable_and_A_does_nothing()
    {
        var model = new OverlayModel();
        model.ConfigurePackage();

        model.IsAvailable(OverlayItem.CloseGame).ShouldBeFalse();
        model.Selected.ShouldNotBe(OverlayItem.CloseGame);
    }

    [Fact]
    public void A_opens_the_question_and_does_not_close_anything_yet()
    {
        OverlayModel model = Configured();
        model.Selected.ShouldBe(OverlayItem.CloseGame);

        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.None);

        model.ConfirmingCloseGame.ShouldBeTrue();
    }

    [Fact]
    public void A_on_the_question_asks_to_close_the_game()
    {
        OverlayModel model = Configured();
        model.Handle(NavInput.Confirm);

        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.CloseGame);

        model.ConfirmingCloseGame.ShouldBeFalse();
    }

    [Fact]
    public void B_on_the_question_cancels_and_the_overlay_stays_open()
    {
        OverlayModel model = Configured();
        model.Handle(NavInput.Confirm);

        model.Handle(NavInput.Back).ShouldBe(OverlayRequest.None);

        model.ConfirmingCloseGame.ShouldBeFalse();
        model.Screen.ShouldBe(OverlayScreen.Home);
    }

    [Fact]
    public void While_the_question_is_open_the_other_buttons_do_nothing_and_the_tabs_wait()
    {
        OverlayModel model = Configured();
        model.ConfigureWindows(null);
        model.Handle(NavInput.Confirm);

        model.Handle(NavInput.Down).ShouldBe(OverlayRequest.None);
        model.Handle(NavInput.NextTab).ShouldBe(OverlayRequest.None);

        model.ConfirmingCloseGame.ShouldBeTrue();
        model.Selected.ShouldBe(OverlayItem.CloseGame);
        model.Screen.ShouldBe(OverlayScreen.Home);
    }

    [Fact]
    public void It_keeps_working_after_a_restore()
    {
        OverlayModel model = Configured();

        model.MarkRestored();

        model.IsAvailable(OverlayItem.CloseGame).ShouldBeTrue();
    }
}

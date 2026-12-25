using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using Xunit;

namespace SunshineHelper.Application.Tests.Overlay;

/// <summary>CE5: "Desktop mode" on the Problem tab asks first and is only there when it can work
/// (docs/adr/0070-modo-desktop-para-corrigir-erros.md).</summary>
public class OverlayModelDesktopModeTests
{
    private static OverlayModel OnTheRow(bool offered = true, bool canEndSession = true)
    {
        var model = new OverlayModel();
        model.ConfigurePackage();
        model.ConfigureEndSession();
        if (offered)
        {
            model.ConfigureDesktopMode();
        }

        model.ShowEndSession(canEndSession);
        OverlayTabs.Go(model, OverlayScreen.Problem);
        model.Handle(NavInput.Down);
        return model;
    }

    [Fact]
    public void The_row_comes_after_restore_and_asks_before_opening()
    {
        var model = OnTheRow();

        model.Selected.ShouldBe(OverlayItem.DesktopMode);
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.None);
        model.ConfirmingDesktopMode.ShouldBeTrue();

        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.OpenDesktopMode);
        model.ConfirmingDesktopMode.ShouldBeFalse();
    }

    [Fact]
    public void B_gives_up_and_stays_on_the_tab()
    {
        var model = OnTheRow();
        model.Handle(NavInput.Confirm);

        model.Handle(NavInput.Back).ShouldBe(OverlayRequest.None);

        model.ConfirmingDesktopMode.ShouldBeFalse();
        model.Screen.ShouldBe(OverlayScreen.Problem);
        model.Selected.ShouldBe(OverlayItem.DesktopMode);
    }

    [Theory]
    [InlineData(NavInput.Up)]
    [InlineData(NavInput.Down)]
    [InlineData(NavInput.NextTab)]
    [InlineData(NavInput.PrevTab)]
    public void Nothing_moves_under_the_open_question(NavInput input)
    {
        var model = OnTheRow();
        model.Handle(NavInput.Confirm);

        model.Handle(input).ShouldBe(OverlayRequest.None);

        model.ConfirmingDesktopMode.ShouldBeTrue();
        model.Screen.ShouldBe(OverlayScreen.Problem);
        model.Selected.ShouldBe(OverlayItem.DesktopMode);
    }

    [Theory]
    [InlineData(false, true)] // the switch is off
    [InlineData(true, false)] // the stream is not Playnite's by the gatekeeper
    public void Without_the_switch_or_the_gatekeepers_stream_the_row_is_not_there(bool offered, bool canEndSession)
    {
        var model = OnTheRow(offered, canEndSession);

        model.Selected.ShouldBe(OverlayItem.Package);
        model.IsVisible(OverlayItem.DesktopMode).ShouldBeFalse();
    }
}

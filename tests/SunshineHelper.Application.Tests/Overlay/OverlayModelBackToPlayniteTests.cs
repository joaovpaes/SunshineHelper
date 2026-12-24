using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using Xunit;

namespace SunshineHelper.Application.Tests.Overlay;

/// <summary>"Back to Playnite" on the overlay's home screen (E19c): only with the release switch on.</summary>
public class OverlayModelBackToPlayniteTests
{
    private static OverlayModel Configured()
    {
        var model = new OverlayModel();
        model.ConfigurePackage();
        model.ConfigureBackToPlaynite();
        return model;
    }

    [Fact]
    public void Without_the_switch_the_entry_stays_unavailable()
    {
        var model = new OverlayModel();
        model.ConfigurePackage();

        model.IsAvailable(OverlayItem.BackToPlaynite).ShouldBeFalse();
        model.Selected.ShouldBeNull();
    }

    [Fact]
    public void With_the_switch_it_is_the_first_entry_and_A_asks_for_Playnite_without_a_question()
    {
        var model = Configured();

        model.Selected.ShouldBe(OverlayItem.BackToPlaynite);
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.BackToPlaynite);
        model.Confirming.ShouldBeFalse();
    }

    [Fact]
    public void It_keeps_working_after_a_restore()
    {
        var model = Configured();

        model.MarkRestored();

        model.IsAvailable(OverlayItem.BackToPlaynite).ShouldBeTrue();
        model.Selected.ShouldBe(OverlayItem.BackToPlaynite);
    }
}

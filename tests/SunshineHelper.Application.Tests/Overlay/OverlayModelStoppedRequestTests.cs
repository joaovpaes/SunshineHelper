using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Overlay;

/// <summary>What the menu asked for stopped halfway (D-OVERLAY-PRESO-NO-ERRO): it waits for nothing any more, and the same
/// thing can be asked again.</summary>
public class OverlayModelStoppedRequestTests
{
    private static readonly DateTimeOffset _start = new(2026, 12, 24, 20, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_change_that_stopped_stays_picked()
    {
        ClientProfile profile = TestProfiles.FollowClient();
        ActiveEnvironment active = ActiveEnvironment.FromProfile(profile, TestProfiles.Request());
        var adjust = new AdjustModel(active, [profile], TestProfiles.Request(), []);
        var model = new OverlayModel();
        model.Configure(new ProfilesModel([profile], TestProfiles.Request(), profile.Id, profile.Id), adjust);
        OverlayTabs.Go(model, OverlayScreen.Adjust);
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Right);
        model.IsWaiting.ShouldBeFalse();
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.ApplyChange);
        model.IsBusy.ShouldBeTrue();
        model.IsWaiting.ShouldBeTrue();

        model.RequestStopped();

        model.IsBusy.ShouldBeFalse();
        model.IsWaiting.ShouldBeFalse();
        model.PendingChange.ShouldBeNull();
        adjust.Active.ShouldBe(active);
        adjust.HasPending.ShouldBeTrue();
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.ApplyChange);
    }

    [Fact]
    public void A_save_of_the_controller_that_stopped_can_be_asked_again()
    {
        var control = new ControlModel(AppSettings.CreateDefault(), null);
        var model = new OverlayModel();
        model.ConfigureControl(control);
        OverlayTabs.Go(model, OverlayScreen.Control);
        model.Handle(NavInput.Confirm);
        model.IsWaiting.ShouldBeFalse();
        model.Handle(NavInput.Right).ShouldBe(OverlayRequest.SaveControl);
        control.IsSaving.ShouldBeTrue();
        model.IsWaiting.ShouldBeTrue();

        model.RequestStopped();

        control.IsSaving.ShouldBeFalse();
        model.IsWaiting.ShouldBeFalse();
        model.Handle(NavInput.Right).ShouldBe(OverlayRequest.SaveControl);
    }

    [Fact]
    public void A_window_that_was_not_closed_can_be_asked_to_close_again()
    {
        var game = new DesktopWindow(10, "Game", new ProcessIdentity(1, "Charlie", _start.AddMinutes(1)), false, false);
        var windows = new WindowsModel([game], new WindowRules(AppSettings.CreateDefault(), _start));
        var model = new OverlayModel();
        model.ConfigureWindows(windows);
        OverlayTabs.Go(model, OverlayScreen.Windows);
        model.Handle(NavInput.X);
        model.IsWaiting.ShouldBeFalse();
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.CloseWindow);
        windows.IsBusy.ShouldBeTrue();
        model.IsWaiting.ShouldBeTrue();

        model.RequestStopped();

        windows.IsBusy.ShouldBeFalse();
        model.IsWaiting.ShouldBeFalse();
        model.Handle(NavInput.X);
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.CloseWindow);
        model.PendingWindow.ShouldBe(game);
    }
}

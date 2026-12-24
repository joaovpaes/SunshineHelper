using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;

namespace SunshineHelper.Application.Tests.Overlay;

/// <summary>Walks the overlay's tabs the way a thumb does: RB until the tab shows.</summary>
internal static class OverlayTabs
{
    public static void Go(OverlayModel model, OverlayScreen screen)
    {
        for (int i = 0; i < OverlayModel.Tabs.Count && model.Screen != screen; i++)
        {
            model.Handle(NavInput.NextTab).ShouldBe(OverlayRequest.None);
        }

        model.Screen.ShouldBe(screen);
    }
}

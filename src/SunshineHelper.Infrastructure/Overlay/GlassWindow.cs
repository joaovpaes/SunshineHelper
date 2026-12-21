using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Controls;

namespace SunshineHelper.Infrastructure.Overlay;

/// <summary>
/// Lets the Windows compositor (DWM) mix a window with what is behind it, pixel by pixel. WPF's own way
/// (<c>AllowsTransparency</c>) copies the whole window back from the graphics card on every frame, which lowers the frame
/// rate of a full-screen window (D-OVERLAY-PAUSA-QUADROS, docs/adr/0015-overlay-pelo-controle.md).
/// </summary>
public static class GlassWindow
{
    /// <summary>Call once the window has a handle. The window must also clear its background to transparent.
    /// False when Windows refused.</summary>
    public static bool Apply(nint window)
    {
        // -1 on every side: the whole window, not only a frame.
        var margins = new MARGINS { cxLeftWidth = -1, cxRightWidth = -1, cyTopHeight = -1, cyBottomHeight = -1 };
        return PInvoke.DwmExtendFrameIntoClientArea((HWND)window, in margins).Succeeded;
    }

    /// <summary>Undoes <see cref="Apply"/>: the window is drawn opaque again (PV2, the picture of the frozen game).
    /// False when Windows refused.</summary>
    public static bool Remove(nint window)
    {
        var margins = default(MARGINS);
        return PInvoke.DwmExtendFrameIntoClientArea((HWND)window, in margins).Succeeded;
    }
}

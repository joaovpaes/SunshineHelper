using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace SunshineHelper.Infrastructure.Transitions;

/// <summary>
/// Window styles of the transition curtain (E23): never takes the focus, the mouse goes through it, and Windows fades it as a
/// whole (layered window), so WPF keeps drawing it with the graphics card. WPF removes the layered style from a window that is
/// not transparent; <see cref="KeepLayered"/> answers <c>WM_STYLECHANGING</c> to keep it.
/// </summary>
public static class ClickThroughWindow
{
    private const int LayeredStyle = 0x00080000;
    private const int ClickThroughStyle = 0x00000020;
    private const int ToolWindowStyle = 0x00000080;
    private const int NoActivateStyle = 0x08000000;
    private const int Styles = LayeredStyle | ClickThroughStyle | ToolWindowStyle | NoActivateStyle;

    private const int ExStyleIndex = -20;

    /// <summary>Call after the window has a handle and a hook that calls <see cref="KeepLayered"/>.</summary>
    public static void Apply(nint window) => Add(window, Styles);

    /// <summary>Only the fade: the preview of the curtain (E18t-2b) takes the focus and the clicks.</summary>
    public static void ApplyFadeOnly(nint window) => Add(window, LayeredStyle | ToolWindowStyle);

    /// <summary>With <paramref name="on"/>, the window takes the mouse instead of letting it through, so its own pointer
    /// (none) is the one on screen; it still never takes the focus.</summary>
    public static void CatchMouse(nint window, bool on)
    {
        var index = (WINDOW_LONG_PTR_INDEX)ExStyleIndex;
        int style = PInvoke.GetWindowLong((HWND)window, index);
        _ = PInvoke.SetWindowLong((HWND)window, index, on ? style & ~ClickThroughStyle : style | ClickThroughStyle);
    }

    /// <summary>Puts the window above every other one that also stays on top, without the focus.</summary>
    public static void Raise(nint window) => _ = PInvoke.SetWindowPos(
        (HWND)window,
        (HWND)(nint)(-1), // HWND_TOPMOST
        0,
        0,
        0,
        0,
        SET_WINDOW_POS_FLAGS.SWP_NOMOVE | SET_WINDOW_POS_FLAGS.SWP_NOSIZE | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE);

    public static bool IsApplied(nint window) =>
        (PInvoke.GetWindowLong((HWND)window, (WINDOW_LONG_PTR_INDEX)ExStyleIndex) & Styles) == Styles;

    /// <summary>For <c>WM_STYLECHANGING</c>: <paramref name="wParam"/> says which style, <paramref name="lParam"/> points to
    /// the old and new values. True when the message was about the extended style and the layered bit was put back.</summary>
    public static bool KeepLayered(nint wParam, nint lParam)
    {
        if ((int)wParam != ExStyleIndex)
        {
            return false;
        }

        Marshal.WriteInt32(lParam, sizeof(int), Marshal.ReadInt32(lParam, sizeof(int)) | LayeredStyle);
        return true;
    }

    private static void Add(nint window, int styles)
    {
        var index = (WINDOW_LONG_PTR_INDEX)ExStyleIndex;
        int style = PInvoke.GetWindowLong((HWND)window, index);
        _ = PInvoke.SetWindowLong((HWND)window, index, style | styles);
    }

    /// <summary>0 is invisible, 255 is solid.</summary>
    public static void SetAlpha(nint window, byte alpha) =>
        _ = PInvoke.SetLayeredWindowAttributes((HWND)window, default, alpha, LAYERED_WINDOW_ATTRIBUTES_FLAGS.LWA_ALPHA);
}

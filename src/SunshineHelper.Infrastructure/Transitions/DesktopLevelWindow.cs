using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace SunshineHelper.Infrastructure.Transitions;

/// <summary>
/// The session backdrop's place among the windows (E25b, addendum E25 of docs/adr/0034-transicoes-sem-windows.md): just above
/// the desktop, never with the focus, out of the taskbar and of Alt+Tab. Not at the very bottom: the desktop would cover it
/// there. The mouse does not go through it, so a click on the black never reaches a desktop icon hidden behind it.
/// </summary>
public static class DesktopLevelWindow
{
    private const int ToolWindowStyle = 0x00000080;
    private const int NoActivateStyle = 0x08000000;
    private const int TopmostStyle = 0x00000008;
    private const int Styles = ToolWindowStyle | NoActivateStyle;
    private const int ExStyleIndex = -20;

    private const uint NoZOrder = 0x0004;

    /// <summary>Call after the window has a handle, before it is shown.</summary>
    public static void ApplyStyles(nint window)
    {
        var index = (WINDOW_LONG_PTR_INDEX)ExStyleIndex;
        int style = PInvoke.GetWindowLong((HWND)window, index);
        _ = PInvoke.SetWindowLong((HWND)window, index, style | Styles);
    }

    /// <summary>Moves the window right above the desktop, without moving, sizing or activating it. False when Windows did
    /// not take it.</summary>
    public static bool PlaceAboveDesktop(nint window)
    {
        HWND desktop = PInvoke.FindWindow("Progman", null);
        HWND insertAfter;
        SET_WINDOW_POS_FLAGS flags = SET_WINDOW_POS_FLAGS.SWP_NOMOVE | SET_WINDOW_POS_FLAGS.SWP_NOSIZE | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE;
        if (desktop.IsNull)
        {
            insertAfter = (HWND)1; // HWND_BOTTOM: no Explorer, no desktop to stay above.
        }
        else
        {
            // "Insert after" means "go behind": behind the window that sits right above the desktop.
            insertAfter = PInvoke.GetWindow(desktop, GET_WINDOW_CMD.GW_HWNDPREV);
            if (insertAfter.Value == window)
            {
                return true; // Already there.
            }

            if (insertAfter.IsNull || IsTopmost(insertAfter))
            {
                // Only always-on-top windows above the desktop: a new window is already above the desktop and below them.
                flags |= SET_WINDOW_POS_FLAGS.SWP_NOZORDER;
            }
        }

        return PInvoke.SetWindowPos((HWND)window, insertAfter, 0, 0, 0, 0, flags);
    }

    /// <summary>For <c>WM_WINDOWPOSCHANGING</c> outside <see cref="PlaceAboveDesktop"/>: keeps the window where it is in the
    /// pile, so showing it or a click never brings it in front of the game.</summary>
    public static void KeepZOrder(nint lParam)
    {
        // WINDOWPOS: hwnd, hwndInsertAfter, x, y, cx, cy, flags.
        int offset = (IntPtr.Size * 2) + (sizeof(int) * 4);
        Marshal.WriteInt32(lParam, offset, (int)((uint)Marshal.ReadInt32(lParam, offset) | NoZOrder));
    }

    private static bool IsTopmost(HWND window) =>
        (PInvoke.GetWindowLong(window, (WINDOW_LONG_PTR_INDEX)ExStyleIndex) & TopmostStyle) != 0;
}

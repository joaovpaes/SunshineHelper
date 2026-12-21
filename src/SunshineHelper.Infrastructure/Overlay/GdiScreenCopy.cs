using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.WindowsAndMessaging;

namespace SunshineHelper.Infrastructure.Overlay;

/// <summary>
/// Copies the main screen as it is now into a bitmap (PV2, D-OVERLAY-PAUSA-QUADROS, switch <c>overlay.coverGame</c>): the
/// overlay window shows the copy of the frozen game under its veil, opaque, so with FreeSync the screen no longer follows
/// the stopped game. The copy is in SDR colors, whatever the screen is in.
/// </summary>
public static class GdiScreenCopy
{
    /// <summary>Copies the screen and hands the bitmap to <paramref name="use"/>, which must make its own copy: the bitmap
    /// is deleted right after. Null when Windows refused a step.</summary>
    public static T? Copy<T>(Func<nint, int, int, T> use)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(use);
        int width = PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CXSCREEN);
        int height = PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CYSCREEN);
        if (width <= 0 || height <= 0)
        {
            return null;
        }

        HDC screen = PInvoke.GetDC(HWND.Null);
        if (screen.Value == 0)
        {
            return null;
        }

        HDC memory = default;
        HBITMAP bitmap = default;
        HGDIOBJ previous = default;
        try
        {
            memory = PInvoke.CreateCompatibleDC(screen);
            if (memory.Value == 0)
            {
                return null;
            }

            bitmap = PInvoke.CreateCompatibleBitmap(screen, width, height);
            if (bitmap.IsNull)
            {
                return null;
            }

            previous = PInvoke.SelectObject(memory, bitmap);
            if (!PInvoke.BitBlt(memory, 0, 0, width, height, screen, 0, 0, ROP_CODE.SRCCOPY))
            {
                return null;
            }

            // Out of the memory context first: a bitmap still selected in one cannot be read.
            _ = PInvoke.SelectObject(memory, previous);
            previous = default;
            return use(bitmap, width, height);
        }
        finally
        {
            if (!previous.IsNull)
            {
                _ = PInvoke.SelectObject(memory, previous);
            }

            if (!bitmap.IsNull)
            {
                _ = PInvoke.DeleteObject(bitmap);
            }

            if (memory.Value != 0)
            {
                _ = PInvoke.DeleteDC(memory);
            }

            _ = PInvoke.ReleaseDC(HWND.Null, screen);
        }
    }
}

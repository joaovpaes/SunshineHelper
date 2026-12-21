using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.HiDpi;
using Windows.Win32.UI.WindowsAndMessaging;

namespace SunshineHelper.Infrastructure.Overlay;

/// <summary>
/// Copies the main screen as it is now into a bitmap (PV2, D-OVERLAY-PAUSA-QUADROS, switch <c>overlay.coverGame</c>): the
/// overlay window shows the copy of the frozen game under its veil, opaque, so with FreeSync the screen no longer follows
/// the stopped game. The copy is in SDR colors, whatever the screen is in.
/// </summary>
public static class GdiScreenCopy
{
    /// <summary>DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 (-4 in WinUser.h): the thread sees the real pixels.</summary>
    private static readonly DPI_AWARENESS_CONTEXT _perMonitorAwareV2 = new(-4);

    /// <summary>Copies the screen and hands the bitmap to <paramref name="use"/>, which must make its own copy: the bitmap
    /// is deleted right after. Null when Windows refused a step.</summary>
    public static T? Copy<T>(Func<nint, int, int, T> use)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(use);

        // D-OVERLAY-FOTO-ZOOM: the app keeps the scale Windows had when it signed in. When a session changes the
        // resolution and Windows the scale, it shows the app a smaller screen, and the copy took only its top left
        // corner, stretched over the whole window. For the copy alone the thread sees the real pixels.
        // Always true on the Windows 11 the app needs (P14); the check only tells the analyzer.
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 14393))
        {
            return CopyInRealPixels(use);
        }

        DPI_AWARENESS_CONTEXT before = PInvoke.SetThreadDpiAwarenessContext(_perMonitorAwareV2);
        try
        {
            return CopyInRealPixels(use);
        }
        finally
        {
            if (before != default)
            {
                _ = PInvoke.SetThreadDpiAwarenessContext(before);
            }
        }
    }

    /// <summary>The size of the main screen as the app sees it, in its own scale (for the log).</summary>
    public static (int Width, int Height) SeenSize() =>
        (PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CXSCREEN), PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CYSCREEN));

    private static T? CopyInRealPixels<T>(Func<nint, int, int, T> use)
        where T : class
    {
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

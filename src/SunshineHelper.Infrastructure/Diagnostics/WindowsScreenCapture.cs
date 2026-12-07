using SunshineHelper.Infrastructure.CloseGame;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.WindowsAndMessaging;

namespace SunshineHelper.Infrastructure.Diagnostics;

/// <summary>
/// A picture of the main monitor as a PNG, for "Mark problem" (T3). Only the main monitor, kept
/// on this PC and never sent (P11). Never throws: any failure answers null.
/// </summary>
public static class WindowsScreenCapture
{
    // A 5K screen is about 59 MB of pixels: more than that is not a screen worth keeping.
    private const long MaxPixelBytes = 80L * 1024 * 1024;

    public static byte[]? CapturePrimaryAsPng()
    {
        try
        {
            return WindowLayout.InPhysicalPixels(Capture);
        }
        catch (Exception ex) when (ex is InvalidOperationException or OutOfMemoryException or ArgumentException or OverflowException)
        {
            return null;
        }
    }

    private static unsafe byte[]? Capture()
    {
        int width = PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CXSCREEN);
        int height = PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CYSCREEN);
        if (width <= 0 || height <= 0 || (long)width * height * 4 > MaxPixelBytes)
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
        try
        {
            memory = PInvoke.CreateCompatibleDC(screen);
            bitmap = PInvoke.CreateCompatibleBitmap(screen, width, height);
            if (memory.Value == 0 || bitmap.Value == 0)
            {
                return null;
            }

            HGDIOBJ previous = PInvoke.SelectObject(memory, bitmap);
            bool copied = PInvoke.BitBlt(memory, 0, 0, width, height, screen, 0, 0, ROP_CODE.SRCCOPY);
            _ = PInvoke.SelectObject(memory, previous);
            if (!copied)
            {
                return null;
            }

            byte[] pixels = new byte[width * height * 4];
            var info = new BITMAPINFO();
            info.bmiHeader.biSize = (uint)sizeof(BITMAPINFOHEADER);
            info.bmiHeader.biWidth = width;
            info.bmiHeader.biHeight = -height; // top-down rows
            info.bmiHeader.biPlanes = 1;
            info.bmiHeader.biBitCount = 32;

            int lines;
            fixed (byte* buffer = pixels)
            {
                lines = PInvoke.GetDIBits(memory, bitmap, 0, (uint)height, buffer, &info, DIB_USAGE.DIB_RGB_COLORS);
            }

            return lines == height ? PngEncoder.Encode(width, height, pixels) : null;
        }
        finally
        {
            if (bitmap.Value != 0)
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

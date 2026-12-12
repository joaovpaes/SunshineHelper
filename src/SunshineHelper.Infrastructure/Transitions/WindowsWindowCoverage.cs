using SunshineHelper.Application.Transitions;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;

namespace SunshineHelper.Infrastructure.Transitions;

/// <summary>Reads the rectangle of a window and of the monitor it is on. Read-only.</summary>
public sealed class WindowsWindowCoverage : IWindowCoverage
{
    public bool CoversItsMonitor(nint window)
    {
        var handle = new HWND(window);
        if (!PInvoke.GetWindowRect(handle, out RECT rect))
        {
            return false;
        }

        var info = new MONITORINFO { cbSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf<MONITORINFO>() };
        return PInvoke.GetMonitorInfo(PInvoke.MonitorFromWindow(handle, MONITOR_FROM_FLAGS.MONITOR_DEFAULTTONEAREST), ref info)
            && rect.left <= info.rcMonitor.left
            && rect.top <= info.rcMonitor.top
            && rect.right >= info.rcMonitor.right
            && rect.bottom >= info.rcMonitor.bottom;
    }
}

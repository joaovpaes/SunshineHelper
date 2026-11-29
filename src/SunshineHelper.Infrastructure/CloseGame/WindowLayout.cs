using System.Globalization;
using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;

namespace SunshineHelper.Infrastructure.CloseGame;

/// <summary>
/// One line of text about where a window sits on the screen, for the log. Made to find out why
/// the taskbar stays over the full-screen launcher after the resolution changed during a stream:
/// the window's size against the monitor's, whether it is in front, and the taskbar. Changes
/// nothing in any window.
/// </summary>
public static class WindowLayout
{
    private const string TaskbarClass = "Shell_TrayWnd";

    /// <summary>For example
    /// <c>window 0,0 3840x2160; monitor 0,0 3840x2160; covers monitor: yes; in front: yes;
    /// taskbar 0,2100 3840x60 (visible)</c>.</summary>
    public static unsafe string Describe(nint window)
    {
        if (window == 0)
        {
            return "window not readable";
        }

        var handle = new HWND(window);
        RECT rect;
        if (!PInvoke.GetWindowRect(handle, &rect))
        {
            return "window not readable";
        }

        string monitorText = "unknown";
        string covers = "unknown";
        HMONITOR monitor = PInvoke.MonitorFromWindow(handle, MONITOR_FROM_FLAGS.MONITOR_DEFAULTTONEAREST);
        var info = new MONITORINFO { cbSize = (uint)Marshal.SizeOf<MONITORINFO>() };
        if (monitor.Value != 0 && PInvoke.GetMonitorInfo(monitor, &info))
        {
            RECT area = info.rcMonitor;
            monitorText = Format(area);
            covers = rect.left <= area.left && rect.top <= area.top && rect.right >= area.right && rect.bottom >= area.bottom
                ? "yes"
                : "no";
        }

        string inFront = PInvoke.GetForegroundWindow().Value == window ? "yes" : "no";

        return string.Create(
            CultureInfo.InvariantCulture,
            $"window {Format(rect)}; monitor {monitorText}; covers monitor: {covers}; in front: {inFront}; taskbar {DescribeTaskbar()}");
    }

    private static unsafe string DescribeTaskbar()
    {
        HWND taskbar = PInvoke.FindWindow(TaskbarClass, null);
        if (taskbar.Value == 0)
        {
            return "not found";
        }

        RECT rect;
        if (!PInvoke.GetWindowRect(taskbar, &rect))
        {
            return "not readable";
        }

        string visible = PInvoke.IsWindowVisible(taskbar) ? "visible" : "hidden";
        return string.Create(CultureInfo.InvariantCulture, $"{Format(rect)} ({visible})");
    }

    private static string Format(RECT rect) =>
        string.Create(CultureInfo.InvariantCulture, $"{rect.left},{rect.top} {rect.right - rect.left}x{rect.bottom - rect.top}");
}

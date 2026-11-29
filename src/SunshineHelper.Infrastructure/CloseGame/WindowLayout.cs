using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using SunshineHelper.Application.CloseGame;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.HiDpi;
using Windows.Win32.UI.WindowsAndMessaging;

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

    // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 is defined in the Windows headers as the handle
    // value -4; the CsWin32 version this project pins does not generate it by name.
    private static readonly DPI_AWARENESS_CONTEXT _perMonitorAwareV2 = new((nint)(-4));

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
            covers = Covers(rect, area) ? "yes" : "no";
        }

        string inFront = PInvoke.GetForegroundWindow().Value == window ? "yes" : "no";

        return string.Create(
            CultureInfo.InvariantCulture,
            $"window {Format(rect)}; monitor {monitorText}; covers monitor: {covers}; in front: {inFront}; taskbar {DescribeTaskbar()}");
    }

    private const int MaxWindowsScanned = 2000;

    /// <summary>The top-level windows that belong to the process (any state), in Z order.</summary>
    public static unsafe List<nint> TopLevelWindows(int processId)
    {
        var found = new List<nint>();
        HWND current = default;
        for (int scanned = 0; scanned < MaxWindowsScanned; scanned++)
        {
            current = PInvoke.FindWindowEx(default, current, default(PCWSTR), default(PCWSTR));
            if (current.Value == 0)
            {
                break;
            }

            uint owner = 0;
            _ = PInvoke.GetWindowThreadProcessId(current, &owner);
            if (owner == (uint)processId)
            {
                found.Add(current.Value);
            }
        }

        return found;
    }

    /// <summary>The window of the process that is on the screen: visible, not minimized, and
    /// the largest of those. Zero when there is none (a minimized window does not count: its
    /// rectangle is the parking spot at -32000,-32000 and bringing it "to the front" shows
    /// nothing). <c>Process.MainWindowHandle</c> may point at such a window.</summary>
    public static unsafe nint PickShownWindow(int processId)
    {
        nint best = 0;
        long bestArea = -1;
        foreach (nint window in TopLevelWindows(processId))
        {
            var handle = new HWND(window);
            RECT rect;
            if (!PInvoke.IsWindowVisible(handle) || PInvoke.IsIconic(handle) || !PInvoke.GetWindowRect(handle, &rect))
            {
                continue;
            }

            long area = (long)(rect.right - rect.left) * (rect.bottom - rect.top);
            if (area > bestArea)
            {
                best = window;
                bestArea = area;
            }
        }

        return best;
    }

    /// <summary>A visible window of the process that is minimized, or zero.</summary>
    public static nint FindMinimizedWindow(int processId)
    {
        foreach (nint window in TopLevelWindows(processId))
        {
            var handle = new HWND(window);
            if (PInvoke.IsWindowVisible(handle) && PInvoke.IsIconic(handle))
            {
                return window;
            }
        }

        return 0;
    }

    /// <summary>Asks Windows to bring the window back if it is minimized, then to the front.</summary>
    public static bool Raise(nint window)
    {
        if (window == 0)
        {
            return false;
        }

        var handle = new HWND(window);
        if (PInvoke.IsIconic(handle))
        {
            _ = PInvoke.ShowWindow(handle, SHOW_WINDOW_CMD.SW_RESTORE);
        }

        return PInvoke.SetForegroundWindow(handle);
    }

    /// <summary>One piece of text with every top-level window of the process: handle, shown or
    /// hidden, minimized or not, rectangle. For the log.</summary>
    public static unsafe string DescribeProcessWindows(int processId)
    {
        List<nint> windows = TopLevelWindows(processId);
        if (windows.Count == 0)
        {
            return "no windows";
        }

        var text = new StringBuilder();
        foreach (nint window in windows)
        {
            var handle = new HWND(window);
            RECT rect;
            string size = PInvoke.GetWindowRect(handle, &rect) ? Format(rect) : "unreadable";
            string shown = PInvoke.IsWindowVisible(handle) ? "visible" : "hidden";
            string state = PInvoke.IsIconic(handle) ? "minimized" : "normal";
            if (text.Length > 0)
            {
                text.Append(" | ");
            }

            text.Append(string.Create(CultureInfo.InvariantCulture, $"0x{window:x} {shown} {state} {size}"));
        }

        return text.ToString();
    }

    /// <summary>Runs <paramref name="read"/> with this thread seeing real screen pixels. The app
    /// is DPI aware for the scale the screen had when it started; after the resolution (and with
    /// it the Windows scale) changes during a stream, Windows would otherwise hand it scaled
    /// coordinates (a 3840x2160 screen at 150% reads as 2560x1440), and a window that misses
    /// the edge by a few pixels could be rounded into looking right, or wrong.</summary>
    public static T InPhysicalPixels<T>(Func<T> read)
    {
        ArgumentNullException.ThrowIfNull(read);

        // Per-thread DPI awareness exists from Windows 10 1607; older systems just read scaled.
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 14393))
        {
            return read();
        }

        DPI_AWARENESS_CONTEXT previous = PInvoke.SetThreadDpiAwarenessContext(_perMonitorAwareV2);
        try
        {
            return read();
        }
        finally
        {
            // Fails harmlessly (and changes nothing) when the first call failed.
            _ = PInvoke.SetThreadDpiAwarenessContext(previous);
        }
    }

    /// <summary>See <see cref="IGameWindowController.FitToMonitor"/>. Only a window at least as
    /// large as its monitor in both directions counts as full screen: a maximized desktop window
    /// stops at the taskbar and is left alone. Call it inside
    /// <see cref="InPhysicalPixels{T}(Func{T})"/>.</summary>
    public static unsafe LauncherFit FitToMonitor(nint window)
    {
        if (window == 0)
        {
            return LauncherFit.NoWindow;
        }

        var handle = new HWND(window);
        if (!PInvoke.IsWindowVisible(handle) || PInvoke.IsIconic(handle))
        {
            return LauncherFit.NoWindow;
        }

        RECT rect;
        if (!PInvoke.GetWindowRect(handle, &rect))
        {
            return LauncherFit.Failed;
        }

        HMONITOR monitor = PInvoke.MonitorFromWindow(handle, MONITOR_FROM_FLAGS.MONITOR_DEFAULTTONEAREST);
        var info = new MONITORINFO { cbSize = (uint)Marshal.SizeOf<MONITORINFO>() };
        if (monitor.Value == 0 || !PInvoke.GetMonitorInfo(monitor, &info))
        {
            return LauncherFit.Failed;
        }

        RECT area = info.rcMonitor;
        if (Covers(rect, area))
        {
            return LauncherFit.AlreadyCovers;
        }

        int monitorWidth = area.right - area.left;
        int monitorHeight = area.bottom - area.top;
        if (rect.right - rect.left < monitorWidth || rect.bottom - rect.top < monitorHeight)
        {
            return LauncherFit.NotFullScreen;
        }

        bool moved = PInvoke.SetWindowPos(
            handle,
            default,
            area.left,
            area.top,
            monitorWidth,
            monitorHeight,
            SET_WINDOW_POS_FLAGS.SWP_NOZORDER | SET_WINDOW_POS_FLAGS.SWP_NOOWNERZORDER | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE);
        if (!moved || !PInvoke.GetWindowRect(handle, &rect))
        {
            return LauncherFit.Failed;
        }

        return Covers(rect, area) ? LauncherFit.Fitted : LauncherFit.Failed;
    }

    private static bool Covers(RECT window, RECT area) =>
        window.left <= area.left && window.top <= area.top && window.right >= area.right && window.bottom >= area.bottom;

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

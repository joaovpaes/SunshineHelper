using System.Diagnostics;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Infrastructure.CloseGame;
using SunshineHelper.Infrastructure.Launcher;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Dwm;
using Windows.Win32.UI.WindowsAndMessaging;

namespace SunshineHelper.Infrastructure.DesktopWindows;

/// <summary>
/// The program windows on the desktop, as Alt+Tab would show them, for the overlay's Windows
/// screen (docs/adr/0021-tela-janelas-do-overlay.md). Reads only: nothing here changes a window
/// except <see cref="Restore"/>, which un-minimizes the window the person chose to bring to the
/// front. A program that runs as administrator cannot be opened, so it is identified from the
/// system's process list, the same way the close-game combo does it.
/// </summary>
public sealed class WindowsDesktopWindowList : IDesktopWindowList
{
    private const int MaxWindowsScanned = 2000;
    private const int MaxTitleLength = 512;
    private const int ExStyleIndex = -20;
    private const int ToolWindow = 0x00000080;
    private const int AppWindow = 0x00040000;
    private const int NoActivate = 0x08000000;

    public IReadOnlyList<DesktopWindow> List()
    {
        var found = new List<DesktopWindow>();
        IReadOnlyList<SystemProcess>? system = null;
        int ownId = Environment.ProcessId;
        HWND current = default;
        for (int scanned = 0; scanned < MaxWindowsScanned; scanned++)
        {
            current = PInvoke.FindWindowEx(default, current, default(PCWSTR), default(PCWSTR));
            if (current.Value == 0)
            {
                break;
            }

            if (!IsAltTabWindow(current) || ReadTitle(current) is not { } title)
            {
                continue;
            }

            uint processId = OwnerProcessId(current);
            if (processId == 0 || processId == (uint)ownId)
            {
                continue;
            }

            var (identity, elevated) = Identify((int)processId, ref system);
            found.Add(new DesktopWindow(current.Value, title, identity, elevated, PInvoke.IsIconic(current)));
        }

        return found;
    }

    /// <summary>Un-minimizes <paramref name="window"/> when it is minimized, before it is brought
    /// to the front. True when it was minimized.</summary>
    public static bool Restore(nint window)
    {
        var handle = new HWND(window);
        if (!PInvoke.IsIconic(handle))
        {
            return false;
        }

        _ = PInvoke.ShowWindow(handle, SHOW_WINDOW_CMD.SW_RESTORE);
        return true;
    }

    private static (ProcessIdentity? Identity, bool Elevated) Identify(int processId, ref IReadOnlyList<SystemProcess>? system)
    {
        try
        {
            using Process process = Process.GetProcessById(processId);
            if (WindowsProcessController.TryIdentify(process) is { } identity)
            {
                return (identity, false);
            }
        }
        catch (ArgumentException)
        {
            // Ended since the window was seen.
            return (null, false);
        }
        catch (InvalidOperationException)
        {
            return (null, false);
        }

        // Most likely a program that runs as administrator: identified without opening it. The
        // system's list is read once per refresh, and only when it is needed.
        system ??= SystemProcessList.Read();
        return SystemProcessList.Find(system, processId) is { } listed
            ? (listed.ToIdentity(), true)
            : (null, false);
    }

    /// <summary>Visible, without an owner (or asking for a taskbar button), not a tool window,
    /// not one that never takes the focus, and not hidden by the desktop window manager (other
    /// virtual desktops, suspended store apps).</summary>
    private static unsafe bool IsAltTabWindow(HWND window)
    {
        if (!PInvoke.IsWindowVisible(window))
        {
            return false;
        }

        int exStyle = PInvoke.GetWindowLong(window, (WINDOW_LONG_PTR_INDEX)ExStyleIndex);
        bool appWindow = (exStyle & AppWindow) != 0;
        if (!appWindow)
        {
            if ((exStyle & ToolWindow) != 0 || (exStyle & NoActivate) != 0)
            {
                return false;
            }

            if (PInvoke.GetWindow(window, GET_WINDOW_CMD.GW_OWNER).Value != 0)
            {
                return false;
            }
        }

        int cloaked = 0;
        HRESULT result = PInvoke.DwmGetWindowAttribute(window, DWMWINDOWATTRIBUTE.DWMWA_CLOAKED, &cloaked, sizeof(int));
        return result.Failed || cloaked == 0;
    }

    private static unsafe string? ReadTitle(HWND window)
    {
        int length = PInvoke.GetWindowTextLength(window);
        if (length <= 0)
        {
            return null;
        }

        length = Math.Min(length, MaxTitleLength);
        char* buffer = stackalloc char[length + 1];
        int read = PInvoke.GetWindowText(window, new PWSTR(buffer), length + 1);
        if (read <= 0)
        {
            return null;
        }

        string title = new string(buffer, 0, read).Trim();
        return title.Length == 0 ? null : title;
    }

    private static unsafe uint OwnerProcessId(HWND window)
    {
        uint owner = 0;
        _ = PInvoke.GetWindowThreadProcessId(window, &owner);
        return owner;
    }
}

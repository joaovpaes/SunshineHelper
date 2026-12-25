using System.ComponentModel;
using System.Diagnostics;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Domain.Session;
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
    private const int MaxClassLength = 64;
    private const string FrozenCopyClass = "Ghost";
    private const string WindowManager = "dwm";
    private const int ExStyleIndex = -20;
    private const int ToolWindow = 0x00000080;
    private const int AppWindow = 0x00040000;
    private const int NoActivate = 0x08000000;

    private static readonly string _windowsFolder = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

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

            var (identity, elevated, path) = Identify((int)processId, ref system);
            if (IsFrozenCopy(ReadClass(current), identity?.Name))
            {
                continue;
            }

            found.Add(new DesktopWindow(current.Value, title, identity, elevated, PInvoke.IsIconic(current))
            {
                InWindowsFolder = IsInFolder(path, _windowsFolder),
            });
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

    /// <summary>Whether <paramref name="path"/> is inside <paramref name="folder"/>; null when either is not known.</summary>
    public static bool? IsInFolder(string? path, string folder) =>
        string.IsNullOrEmpty(path) || string.IsNullOrEmpty(folder)
            ? null
            : path.StartsWith(folder.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether this is the copy ("not responding") that Windows draws over a frozen window. The real window stays in the
    /// list and takes the actions; the copy belongs to the desktop window manager, which nobody may end.</summary>
    public static bool IsFrozenCopy(string windowClass, string? program) =>
        windowClass == FrozenCopyClass && string.Equals(program, WindowManager, StringComparison.OrdinalIgnoreCase);

    private static (ProcessIdentity? Identity, bool Elevated, string? Path) Identify(int processId, ref IReadOnlyList<SystemProcess>? system)
    {
        try
        {
            using Process process = Process.GetProcessById(processId);
            if (WindowsProcessController.TryIdentify(process) is { } identity)
            {
                return (identity, false, PathOf(process));
            }
        }
        catch (ArgumentException)
        {
            // Ended since the window was seen.
            return (null, false, null);
        }
        catch (InvalidOperationException)
        {
            return (null, false, null);
        }

        // Most likely a program that runs as administrator: identified without opening it. The
        // system's list is read once per refresh, and only when it is needed.
        system ??= SystemProcessList.Read();
        return SystemProcessList.Find(system, processId) is { } listed
            ? (listed.ToIdentity(), true, null)
            : (null, false, null);
    }

    private static string? PathOf(Process process)
    {
        try
        {
            return process.MainModule?.FileName;
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or NotSupportedException)
        {
            // Gone, or Windows does not let this app look inside it.
            return null;
        }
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

    private static unsafe string ReadClass(HWND window)
    {
        char* buffer = stackalloc char[MaxClassLength];
        int read = PInvoke.GetClassName(window, new PWSTR(buffer), MaxClassLength);
        return read > 0 ? new string(buffer, 0, read) : "";
    }

    private static unsafe uint OwnerProcessId(HWND window)
    {
        uint owner = 0;
        _ = PInvoke.GetWindowThreadProcessId(window, &owner);
        return owner;
    }
}

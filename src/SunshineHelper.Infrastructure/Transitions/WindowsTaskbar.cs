using System.Runtime.InteropServices;
using SunshineHelper.Application.Transitions;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace SunshineHelper.Infrastructure.Transitions;

/// <summary>The taskbar's "automatically hide", through the documented app bar message (<c>ABM_GETSTATE</c> and
/// <c>ABM_SETSTATE</c>), the same option as Settings › Personalization › Taskbar. No administrator needed; Explorer
/// saves it, so it outlives a restart (E25a).</summary>
/// <remarks>Hand-written import: CsWin32 does not generate <c>SHAppBarMessage</c> for AnyCPU (its struct differs per
/// architecture). The app is x64 only (P14), and this is the x64 layout.</remarks>
public sealed partial class WindowsTaskbar : ITaskbar
{
    private const uint AbmGetState = 0x4;
    private const uint AbmSetState = 0xA;
    private const uint AbsAutoHide = 0x1;

    public bool? IsAutoHide()
    {
        HWND taskbar = PInvoke.FindWindow("Shell_TrayWnd", null);
        if (taskbar.IsNull)
        {
            return null; // Explorer is not running: there is no taskbar to ask or to change.
        }

        return (ReadState(taskbar) & AbsAutoHide) != 0;
    }

    public bool SetAutoHide(bool hide)
    {
        HWND taskbar = PInvoke.FindWindow("Shell_TrayWnd", null);
        if (taskbar.IsNull)
        {
            return false;
        }

        uint state = ReadState(taskbar);
        var data = new AppBarData
        {
            Size = (uint)Marshal.SizeOf<AppBarData>(),
            Window = taskbar,
            Param = (nint)(hide ? state | AbsAutoHide : state & ~AbsAutoHide),
        };
        _ = SHAppBarMessage(AbmSetState, ref data);

        // The message returns nothing useful: reading it back is the proof Windows took it.
        return ((ReadState(taskbar) & AbsAutoHide) != 0) == hide;
    }

    private static uint ReadState(HWND taskbar)
    {
        var data = new AppBarData { Size = (uint)Marshal.SizeOf<AppBarData>(), Window = taskbar };
        return (uint)SHAppBarMessage(AbmGetState, ref data);
    }

    [LibraryImport("shell32.dll")]
    private static partial nuint SHAppBarMessage(uint message, ref AppBarData data);

    /// <summary>APPBARDATA (shellapi.h), x64.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct AppBarData
    {
        public uint Size;
        public nint Window;
        public uint CallbackMessage;
        public uint Edge;
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
        public nint Param;
    }
}

using SunshineHelper.Application.Transitions;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;

namespace SunshineHelper.Infrastructure.Transitions;

/// <summary>Reads the rectangle of a window and of the monitor it is on, and the window's class. Read-only.</summary>
public sealed class WindowsWindowCoverage : IWindowCoverage
{
    /// <summary>The class of the standard dialog box of Windows. Playnite's safe-mode question is one (read on the PC,
    /// addendum E23-CORTINA-DIALOGO of docs/adr/0034-transicoes-sem-windows.md).</summary>
    public const string QuestionClass = "#32770";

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

    public unsafe bool IsQuestion(nint window)
    {
        const int Size = 16;
        char* buffer = stackalloc char[Size];
        int read = PInvoke.GetClassName(new HWND(window), new PWSTR(buffer), Size);
        return read > 0 && new ReadOnlySpan<char>(buffer, read).SequenceEqual(QuestionClass);
    }
}

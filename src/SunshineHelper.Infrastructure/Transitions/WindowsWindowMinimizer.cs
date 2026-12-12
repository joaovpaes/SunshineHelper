using SunshineHelper.Application.Transitions;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace SunshineHelper.Infrastructure.Transitions;

/// <summary>Minimizes a window without waiting for its program, so a hung store cannot stall the curtain.</summary>
public sealed class WindowsWindowMinimizer : IWindowMinimizer
{
    public bool Minimize(nint window) => window != 0 && PInvoke.ShowWindowAsync((HWND)window, SHOW_WINDOW_CMD.SW_MINIMIZE);
}

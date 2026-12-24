using System.Diagnostics;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Session;
using SunshineHelper.Infrastructure.CloseGame;
using SunshineHelper.Infrastructure.Launcher;
using SunshineHelper.Infrastructure.Overlay;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace SunshineHelper.Infrastructure.Transitions;

/// <summary>The curtain's actions on other programs' windows: minimize (without waiting for the program, so a hung store
/// cannot stall the curtain), restore what it minimized, and bring to the front.</summary>
public sealed class WindowsCurtainWindows : ICurtainWindows
{
    public bool Minimize(nint window) => window != 0 && PInvoke.ShowWindowAsync((HWND)window, SHOW_WINDOW_CMD.SW_MINIMIZE);

    public Task<bool> RestoreAsync(nint window) => Task.Run(async () =>
        window != 0
        && PInvoke.ShowWindowAsync((HWND)window, SHOW_WINDOW_CMD.SW_RESTORE)
        && await WindowsForegroundFocus.FocusAsync(window).ConfigureAwait(false) != FocusOutcome.Refused);

    public Task<bool> FocusAsync(ProcessIdentity process)
    {
        ArgumentNullException.ThrowIfNull(process);
        return Task.Run(() => BringAsync(process));
    }

    private static async Task<bool> BringAsync(ProcessIdentity process)
    {
        using Process? live = WindowsProcessController.FindLive(process);
        if (live is null)
        {
            return false;
        }

        nint window = WindowLayout.PickShownWindow(live.Id);
        if (window == 0)
        {
            window = WindowLayout.FindMinimizedWindow(live.Id);
            _ = window != 0 && PInvoke.ShowWindowAsync((HWND)window, SHOW_WINDOW_CMD.SW_RESTORE);
        }

        return window != 0 && await WindowsForegroundFocus.FocusAsync(window).ConfigureAwait(false) != FocusOutcome.Refused;
    }
}

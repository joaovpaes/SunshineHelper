using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace SunshineHelper.Infrastructure.Pause;

/// <summary>
/// The main window of every program, read in one pass over the windows. <c>Process.MainWindowHandle</c> makes
/// that whole pass again for each process it is asked about, which took most of the time of finding the game to
/// pause (D-OVERLAY-PRIMEIRA-ABERTURA).
/// </summary>
internal static class MainWindows
{
    /// <summary>Process id to window, with the rule of <c>Process.MainWindowHandle</c>: the first top-level window
    /// that is visible and has no owner. A program without one is not in the list.</summary>
    public static unsafe IReadOnlyDictionary<int, nint> ByProcess()
    {
        var found = new Dictionary<int, nint>();
        _ = PInvoke.EnumWindows(
            (window, _) =>
            {
                if (PInvoke.IsWindowVisible(window) && PInvoke.GetWindow(window, GET_WINDOW_CMD.GW_OWNER) == default)
                {
                    uint processId = 0;
                    if (PInvoke.GetWindowThreadProcessId(window, &processId) != 0 && processId != 0)
                    {
                        found.TryAdd((int)processId, window);
                    }
                }

                return true;
            },
            new LPARAM(0));
        return found;
    }
}

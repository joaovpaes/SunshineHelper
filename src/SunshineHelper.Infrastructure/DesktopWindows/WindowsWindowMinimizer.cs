using SunshineHelper.Application.DesktopWindows;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace SunshineHelper.Infrastructure.DesktopWindows;

/// <summary>Minimizes another program's window without waiting stopped for it: a hung one cannot hold the app.</summary>
/// <param name="limit">Longest a window has to obey; 2 s when not given.</param>
public sealed class WindowsWindowMinimizer(TimeSpan? limit = null) : IWindowMinimizer
{
    private static readonly TimeSpan _step = TimeSpan.FromMilliseconds(15);

    private readonly TimeSpan _limit = limit ?? TimeSpan.FromSeconds(2);

    public async Task<bool> MinimizeAsync(nint window, CancellationToken cancellationToken)
    {
        if (IsOutOfTheWay(window))
        {
            return true;
        }

        // Refused at once for a program that runs as administrator.
        if (!PInvoke.ShowWindowAsync((HWND)window, SHOW_WINDOW_CMD.SW_MINIMIZE))
        {
            return false;
        }

        long started = TimeProvider.System.GetTimestamp();
        while (!IsOutOfTheWay(window))
        {
            if (TimeProvider.System.GetElapsedTime(started) >= _limit)
            {
                return false;
            }

            await Task.Delay(_step, cancellationToken).ConfigureAwait(false);
        }

        return true;
    }

    private static bool IsOutOfTheWay(nint window) =>
        !PInvoke.IsWindow((HWND)window) || !PInvoke.IsWindowVisible((HWND)window) || PInvoke.IsIconic((HWND)window);
}

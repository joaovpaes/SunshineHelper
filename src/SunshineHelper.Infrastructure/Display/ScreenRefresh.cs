using Windows.Win32;

namespace SunshineHelper.Infrastructure.Display;

/// <summary>The pace of the screen, told by the Windows compositor (DWM).</summary>
public static class ScreenRefresh
{
    /// <summary>What a frame takes on a 60 Hz screen: the pace when Windows does not tell the real one.</summary>
    private static readonly TimeSpan _usual = TimeSpan.FromMilliseconds(16);

    /// <summary>Ends when Windows has put the next frame on the screen. The wait is on a thread of the pool.</summary>
    public static async Task NextAsync()
    {
        if (!await Task.Run(static () => PInvoke.DwmFlush().Succeeded).ConfigureAwait(false))
        {
            await Task.Delay(_usual).ConfigureAwait(false);
        }
    }
}

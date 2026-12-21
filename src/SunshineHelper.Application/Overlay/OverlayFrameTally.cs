using System.Globalization;
using System.Text;
using SunshineHelper.Application.Controller;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// The overlay's frames over 100 ms by screen (ROADMAP EV6, for PV3): each wait between two ticks of the overlay goes to
/// the screen it showed, and the wait right after a change of screen, which draws the new one, goes apart. Told in one
/// line when the overlay closes; the tablet test sums the lines of a run (tools/tablet_results.ps1). It touches no clock
/// and no window, and a tick only adds to arrays (P13).
/// </summary>
public sealed class OverlayFrameTally
{
    /// <summary>A wait longer than this counts as a slow frame.</summary>
    public const int SlowMs = 100;

    private static readonly OverlayScreen[] _screens = Enum.GetValues<OverlayScreen>();

    // One slot per screen, and the last one for the changes of screen.
    private readonly int[] _frames = new int[_screens.Length + 1];
    private readonly int[] _slow = new int[_screens.Length + 1];
    private readonly TimeSpan[] _longest = new TimeSpan[_screens.Length + 1];
    private TimeSpan? _last;
    private OverlayScreen _lastScreen;

    /// <summary>Forgets what was counted: called when the overlay opens.</summary>
    public void Restart()
    {
        Array.Clear(_frames);
        Array.Clear(_slow);
        Array.Clear(_longest);
        _last = null;
    }

    /// <summary>A tick at <paramref name="now"/>, with <paramref name="screen"/> the screen on view as it begins.</summary>
    public void Tick(TimeSpan now, OverlayScreen screen)
    {
        if (_last is { } last)
        {
            int slot = screen != _lastScreen ? _screens.Length : (int)screen;
            TimeSpan gap = now - last;
            _frames[slot]++;
            if (gap.TotalMilliseconds > SlowMs)
            {
                _slow[slot]++;
            }

            if (gap > _longest[slot])
            {
                _longest[slot] = gap;
            }
        }

        _last = now;
        _lastScreen = screen;
    }

    /// <summary>The line for the log, or null when no wait was counted.</summary>
    public string? Describe()
    {
        var line = new StringBuilder();
        for (int slot = 0; slot < _frames.Length; slot++)
        {
            if (_frames[slot] == 0)
            {
                continue;
            }

            string name = slot == _screens.Length ? "screen changes" : _screens[slot].ToString();
            line.Append(line.Length == 0 ? "frames by screen (frames, over 100 ms, longest ms): " : "; ")
                .Append(CultureInfo.InvariantCulture, $"{name} {_frames[slot]} {_slow[slot]} {(int)Math.Round(_longest[slot].TotalMilliseconds)}");
        }

        return line.Length == 0 ? null : line.ToString();
    }
}

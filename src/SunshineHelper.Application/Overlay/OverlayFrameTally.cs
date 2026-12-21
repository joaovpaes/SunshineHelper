using System.Globalization;
using System.Text;
using SunshineHelper.Application.Controller;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// The overlay's frames over 100 ms by screen (ROADMAP EV6, for PV3): each wait between two ticks of the overlay goes to
/// the screen it showed, and the wait right after a change of screen, which draws the new one, goes apart. Told in one
/// line when the overlay closes; the tablet test sums the lines of a run (tools/tablet_results.ps1). It touches no clock
/// and no window, and a tick only adds to arrays (P13).
/// A wait that begins or ends while a change of resolution, HDR or FPS is under way goes apart too: Windows stalls every
/// window while it switches the screen mode, and moving the change off the overlay's thread did not shorten it (PV3,
/// measured on the tablet on 2026-12-21).
/// </summary>
public sealed class OverlayFrameTally
{
    /// <summary>A wait longer than this counts as a slow frame.</summary>
    public const int SlowMs = 100;

    private static readonly OverlayScreen[] _screens = Enum.GetValues<OverlayScreen>();
    private static readonly int _screenChangeSlot = _screens.Length;
    private static readonly int _displayChangeSlot = _screens.Length + 1;

    // One slot per screen, then one for the changes of screen and one for the changes of the screen mode.
    private readonly int[] _frames = new int[_screens.Length + 2];
    private readonly int[] _slow = new int[_screens.Length + 2];
    private readonly TimeSpan[] _longest = new TimeSpan[_screens.Length + 2];
    private TimeSpan? _last;
    private OverlayScreen _lastScreen;
    private bool _lastChanging;

    /// <summary>Forgets what was counted: called when the overlay opens.</summary>
    public void Restart()
    {
        Array.Clear(_frames);
        Array.Clear(_slow);
        Array.Clear(_longest);
        _last = null;
    }

    /// <summary>A tick at <paramref name="now"/>, with <paramref name="screen"/> the screen on view as it begins, and
    /// <paramref name="changing"/> true while a change of resolution, HDR or FPS is under way.</summary>
    public void Tick(TimeSpan now, OverlayScreen screen, bool changing = false)
    {
        if (_last is { } last)
        {
            int slot = changing || _lastChanging ? _displayChangeSlot
                : screen != _lastScreen ? _screenChangeSlot
                : (int)screen;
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
        _lastChanging = changing;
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

            string name = slot == _displayChangeSlot ? "display changes"
                : slot == _screenChangeSlot ? "screen changes"
                : _screens[slot].ToString();
            line.Append(line.Length == 0 ? "frames by screen (frames, over 100 ms, longest ms): " : "; ")
                .Append(CultureInfo.InvariantCulture, $"{name} {_frames[slot]} {_slow[slot]} {(int)Math.Round(_longest[slot].TotalMilliseconds)}");
        }

        return line.Length == 0 ? null : line.ToString();
    }
}

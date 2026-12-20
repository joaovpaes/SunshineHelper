using System.Globalization;
using System.Text;

namespace SunshineHelper.Application.Overlay;

/// <summary>What was counted: frames, how long they took, how often per second and the longest wait between two.</summary>
public readonly record struct FrameCadenceResult(int Frames, int SpanMs, int PerSecond, int LongestGapMs);

/// <summary>
/// Counts the frames drawn while the overlay slides in or out (D-OVERLAY-FLUIDEZ-60FPS): the app only
/// asks for a rate, and nothing told whether the screen got it. Fed with the instant of each frame; the
/// same instant twice counts once. It touches no clock and no window, so it is tested with plain numbers.
/// It also keeps each wait and when it began (D-OVERLAY-PAUSA-QUADROS): one stall, the app busy for a moment,
/// and an even slowness, the screen or the graphics card, give the same rate but not the same waits.
/// </summary>
public sealed class FrameCadence
{
    /// <summary>The waits told in the line, the longest first.</summary>
    private const int WorstShown = 3;

    /// <summary>A wait longer than this share of the asked interval counts as a slow frame.</summary>
    private const double SlowShare = 1.5;

    private readonly List<(TimeSpan At, TimeSpan Gap)> _gaps = [];
    private TimeSpan? _first;
    private TimeSpan? _last;
    private int _frames;
    private TimeSpan _longestGap;

    /// <summary>Notes a frame drawn at <paramref name="instant"/> (any clock that only goes forward).</summary>
    public void Tick(TimeSpan instant)
    {
        if (_last is { } last)
        {
            if (instant == last)
            {
                return;
            }

            TimeSpan gap = instant - last;
            if (gap > _longestGap)
            {
                _longestGap = gap;
            }

            _gaps.Add((last - (_first ?? last), gap));
        }
        else
        {
            _first = instant;
        }

        _last = instant;
        _frames++;
    }

    public FrameCadenceResult Result
    {
        get
        {
            if (_first is not { } first || _last is not { } last)
            {
                return default;
            }

            double span = (last - first).TotalMilliseconds;
            int perSecond = span <= 0 ? 0 : (int)Math.Round((_frames - 1) * 1000 / span);
            return new FrameCadenceResult(_frames, (int)Math.Round(span), perSecond, (int)Math.Round(_longestGap.TotalMilliseconds));
        }
    }

    /// <summary>The line for the log: what moved, the count, the rate the animation asked for, the median wait, how
    /// many waits were slow and when the worst ones began (milliseconds after the first frame, and their length).</summary>
    public string Describe(string what, int askedPerSecond)
    {
        var result = Result;
        var line = new StringBuilder(string.Create(
            CultureInfo.InvariantCulture,
            $"{what}: {result.Frames} frames in {result.SpanMs} ms ({result.PerSecond} per second), longest gap {result.LongestGapMs} ms; asked for {askedPerSecond} per second"));
        if (_gaps.Count == 0 || askedPerSecond <= 0)
        {
            return line.ToString();
        }

        var byLength = _gaps.Select(g => g.Gap).Order().ToList();
        double slowMs = SlowShare * 1000 / askedPerSecond;
        var slow = _gaps.Where(g => g.Gap.TotalMilliseconds > slowMs).ToList();
        line.Append(CultureInfo.InvariantCulture, $"; median gap {Ms(byLength[byLength.Count / 2])} ms; {slow.Count} slow over {(int)Math.Round(slowMs, MidpointRounding.AwayFromZero)} ms");
        if (slow.Count > 0)
        {
            var worst = slow.OrderByDescending(g => g.Gap).ThenBy(g => g.At).Take(WorstShown)
                .Select(g => string.Create(CultureInfo.InvariantCulture, $"{Ms(g.At)} ms ({Ms(g.Gap)})"));
            line.Append("; worst at ").Append(string.Join(", ", worst));
        }

        return line.ToString();
    }

    private static int Ms(TimeSpan span) => (int)Math.Round(span.TotalMilliseconds);
}

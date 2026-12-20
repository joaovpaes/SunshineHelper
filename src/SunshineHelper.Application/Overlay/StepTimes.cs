using System.Globalization;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// How long each step of a sequence took, for one log line (D-OVERLAY-PRIMEIRA-ABERTURA): the open
/// report has only the total, which does not say which step was slow. It only observes.
/// </summary>
public sealed class StepTimes
{
    private readonly Func<TimeSpan> _now;
    private readonly List<string> _steps = [];
    private TimeSpan _last;

    /// <param name="now">A clock that only goes forward; the first step counts from now.</param>
    public StepTimes(Func<TimeSpan> now)
    {
        ArgumentNullException.ThrowIfNull(now);
        _now = now;
        _last = now();
    }

    /// <summary>Ends the step <paramref name="step"/>: its time is the one since the previous mark.</summary>
    public void Mark(string step)
    {
        TimeSpan now = _now();
        _steps.Add(string.Create(CultureInfo.InvariantCulture, $"{step}-ms={(int)(now - _last).TotalMilliseconds}"));
        _last = now;
    }

    /// <summary>The line for the log: <c>what: step-ms=1; other-ms=2</c>.</summary>
    public string Describe(string what) => what + ": " + (_steps.Count == 0 ? "none" : string.Join("; ", _steps));
}

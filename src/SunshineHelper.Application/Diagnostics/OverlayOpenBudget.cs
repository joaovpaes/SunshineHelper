using System.Globalization;

namespace SunshineHelper.Application.Diagnostics;

/// <summary>What the openings measured: the median <c>open-ms</c>, or null when no line had one.</summary>
public sealed record OverlayOpenTimes(int? MedianMs, bool Within);

/// <summary>
/// The overlay's opening budget (ADR 0043, checked by <c>--ui-test</c> for UX3): the median of the
/// <c>open-ms=</c> of the "open report:" lines must stay under <see cref="LimitMs"/>. The median,
/// so one slow opening of a busy machine does not fail the run.
/// </summary>
public static class OverlayOpenBudget
{
    public const int LimitMs = 150;

    private const string Field = "open-ms=";

    public static OverlayOpenTimes Judge(IEnumerable<string> openReportLines)
    {
        ArgumentNullException.ThrowIfNull(openReportLines);

        List<int> times = [];
        foreach (string line in openReportLines)
        {
            int start = line.IndexOf(Field, StringComparison.Ordinal);
            if (start < 0)
            {
                continue;
            }

            ReadOnlySpan<char> rest = line.AsSpan(start + Field.Length);
            int end = rest.IndexOf(';');
            if (int.TryParse(end < 0 ? rest : rest[..end], NumberStyles.None, CultureInfo.InvariantCulture, out int ms))
            {
                times.Add(ms);
            }
        }

        if (times.Count == 0)
        {
            return new OverlayOpenTimes(null, false);
        }

        times.Sort();
        int middle = times.Count / 2;
        int median = times.Count % 2 == 1 ? times[middle] : (times[middle - 1] + times[middle]) / 2;
        return new OverlayOpenTimes(median, median < LimitMs);
    }
}

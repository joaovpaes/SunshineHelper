using System.Text.RegularExpressions;

namespace SunshineHelper.Application.Diagnostics;

/// <summary>How serious a line of app.log is; <see cref="Other"/> is a line outside the usual format
/// (for example the continuation of an exception).</summary>
public enum LogEntryLevel
{
    Info,
    Warning,
    Error,
    Other,
}

/// <summary>One line of app.log split for the Log screen: time, level, area (the part of the tag before
/// the "#"), and message. Pure, so it is easy to test.</summary>
public sealed partial record LogEntry(string Time, LogEntryLevel Level, string Area, string Message)
{
    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2} (?<time>\d{2}:\d{2}:\d{2})\.\d+ \[(?<level>[A-Z]+)\] (?<tag>[^:\s]+): (?<message>.*)$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex LineFormat();

    /// <summary>Splits a line; one outside the format becomes a message with no time, level or area.</summary>
    public static LogEntry Parse(string line)
    {
        ArgumentNullException.ThrowIfNull(line);

        Match match = LineFormat().Match(line);
        if (!match.Success)
        {
            return new LogEntry(string.Empty, LogEntryLevel.Other, string.Empty, line);
        }

        string tag = match.Groups["tag"].Value;
        int hash = tag.IndexOf('#', StringComparison.Ordinal);
        LogEntryLevel level = match.Groups["level"].Value switch
        {
            "INFO" => LogEntryLevel.Info,
            "WARNING" => LogEntryLevel.Warning,
            "ERROR" => LogEntryLevel.Error,
            _ => LogEntryLevel.Other,
        };

        return new LogEntry(match.Groups["time"].Value, level, hash > 0 ? tag[..hash] : tag, match.Groups["message"].Value);
    }

    /// <summary>The areas present in the lines, most frequent first (then by name), at most <paramref name="max"/>.</summary>
    public static IReadOnlyList<string> Areas(IReadOnlyList<string> lines, int max)
    {
        ArgumentNullException.ThrowIfNull(lines);

        return lines.Select(line => Parse(line).Area)
            .Where(area => area.Length > 0)
            .GroupBy(area => area, StringComparer.Ordinal)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .Take(max)
            .Select(group => group.Key)
            .ToList();
    }

    /// <summary>The lines of one area; without an area, every line.</summary>
    public static IReadOnlyList<string> FilterByArea(IReadOnlyList<string> lines, string? area)
    {
        ArgumentNullException.ThrowIfNull(lines);

        return string.IsNullOrEmpty(area)
            ? lines
            : lines.Where(line => string.Equals(Parse(line).Area, area, StringComparison.Ordinal)).ToList();
    }
}

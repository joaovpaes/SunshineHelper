using System.Globalization;
using System.Text.RegularExpressions;

namespace SunshineHelper.Application.Diagnostics;

public enum EntryLevel
{
    Debug,
    Info,
    Warning,
    Error,
}

/// <summary>One log line of any source, in the PC's local time.</summary>
public sealed record DiagnosticEntry(DateTime Time, string Source, EntryLevel Level, string Area, string Message);

/// <summary>The span of time a diagnostic package covers, in the PC's local time.</summary>
public sealed record DiagnosticWindow(DateTime From, DateTime To)
{
    public bool Contains(DateTime time) => time >= From && time <= To;
}

/// <summary>What one source found: its log lines in the window, a few lines about its
/// setup for the Environment section, and what it could not read.</summary>
public sealed record DiagnosticSourceResult(string Name)
{
    public IReadOnlyList<DiagnosticEntry> Entries { get; init; } = [];

    public IReadOnlyList<string> Environment { get; init; } = [];

    public IReadOnlyList<string> Warnings { get; init; } = [];
}

/// <summary>
/// One place a diagnostic package reads from (the app, Sunshine, ...). Read-only, no
/// administrator, and it never throws for a missing or locked file: it says so in
/// <see cref="DiagnosticSourceResult.Warnings"/> instead (ADR 0038).
/// </summary>
public interface IDiagnosticSource
{
    string Name { get; }

    Task<DiagnosticSourceResult> CollectAsync(DiagnosticWindow window, CancellationToken cancellationToken);
}

/// <summary>Turns the lines of the logs the package knows into <see cref="DiagnosticEntry"/>.</summary>
public static partial class DiagnosticLogParsers
{
    private const string TimeFormat = "yyyy-MM-dd HH:mm:ss.fff";

    /// <summary>The app's own <c>app.log</c>: <c>2026-12-05 10:00:00.123 [INFO] area: message</c>.</summary>
    public static DiagnosticEntry? ParseAppLine(string line)
    {
        var match = AppLine().Match(line);
        if (!match.Success || !TryTime(match.Groups["time"].Value, out var time))
        {
            return null;
        }

        var level = match.Groups["level"].Value.ToUpperInvariant() switch
        {
            "ERROR" => EntryLevel.Error,
            "WARNING" => EntryLevel.Warning,
            "DEBUG" => EntryLevel.Debug,
            _ => EntryLevel.Info,
        };
        return new DiagnosticEntry(time, "app", level, match.Groups["area"].Value, match.Groups["message"].Value);
    }

    /// <summary>Sunshine's log: <c>[2026-12-05 10:00:00.123]: Warning: message</c>.</summary>
    public static DiagnosticEntry? ParseSunshineLine(string line)
    {
        var match = SunshineLine().Match(line);
        if (!match.Success || !TryTime(match.Groups["time"].Value, out var time))
        {
            return null;
        }

        var level = match.Groups["level"].Value.ToUpperInvariant() switch
        {
            "ERROR" or "FATAL" => EntryLevel.Error,
            "WARNING" => EntryLevel.Warning,
            "VERBOSE" or "DEBUG" => EntryLevel.Debug,
            _ => EntryLevel.Info,
        };
        return new DiagnosticEntry(time, "sunshine", level, string.Empty, match.Groups["message"].Value);
    }

    private static bool TryTime(string text, out DateTime time) =>
        DateTime.TryParseExact(text, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out time);

    [GeneratedRegex(@"^(?<time>\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3}) \[(?<level>[A-Za-z]+)\] (?<area>[^:]+): (?<message>.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex AppLine();

    [GeneratedRegex(@"^\[(?<time>\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3})\]: (?<level>[A-Za-z]+): (?<message>.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex SunshineLine();
}

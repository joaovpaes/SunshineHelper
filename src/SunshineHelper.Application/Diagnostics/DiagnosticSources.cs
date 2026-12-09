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
/// <param name="EventId">The event code of an app line (see <see cref="DiagnosticEvents"/>); 0 when the line has none.</param>
public sealed record DiagnosticEntry(DateTime Time, string Source, EntryLevel Level, string Area, string Message, int EventId = 0);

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

    /// <summary>Lines for the State section: what is pending on the PC right now.</summary>
    public IReadOnlyList<string> State { get; init; } = [];

    /// <summary>False for a source with no log: its silence is not worth a hint.</summary>
    public bool HasLog { get; init; } = true;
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

    /// <summary>The app's own <c>app.log</c>: <c>2026-12-05 10:00:00.123 [INFO] area: message</c>, or with the
    /// event code (M19) <c>[INFO] area#2001: message</c>.</summary>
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
        int eventId = int.TryParse(match.Groups["id"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int id) ? id : 0;
        return new DiagnosticEntry(time, "app", level, match.Groups["area"].Value, match.Groups["message"].Value, eventId);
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

    /// <summary>Playnite's logs: <c>05-12 07:31:31.503|WARN |area:message</c>. They carry no year:
    /// it is the latest one that does not put the line after <paramref name="reference"/>.</summary>
    public static DiagnosticEntry? ParsePlayniteLine(string line, DateTime reference)
    {
        var match = PlayniteLine().Match(line);
        if (!match.Success)
        {
            return null;
        }

        string rest = "-" + match.Groups["month"].Value + "-" + match.Groups["day"].Value + " " + match.Groups["time"].Value;
        if (!TryTime(reference.Year.ToString(CultureInfo.InvariantCulture) + rest, out var time) || time > reference.AddDays(1))
        {
            if (!TryTime((reference.Year - 1).ToString(CultureInfo.InvariantCulture) + rest, out time))
            {
                return null;
            }
        }

        var level = match.Groups["level"].Value.ToUpperInvariant() switch
        {
            "ERROR" or "FATAL" => EntryLevel.Error,
            "WARN" => EntryLevel.Warning,
            "DEBUG" or "TRACE" => EntryLevel.Debug,
            _ => EntryLevel.Info,
        };
        return new DiagnosticEntry(time, "playnite", level, match.Groups["area"].Value, match.Groups["message"].Value);
    }

    private static bool TryTime(string text, out DateTime time) =>
        DateTime.TryParseExact(text, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out time);

    [GeneratedRegex(@"^(?<time>\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3}) \[(?<level>[A-Za-z]+)\] (?<area>[^:#]+)(?:#(?<id>\d+))?: (?<message>.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex AppLine();

    [GeneratedRegex(@"^\[(?<time>\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3})\]: (?<level>[A-Za-z]+): (?<message>.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex SunshineLine();

    [GeneratedRegex(@"^(?<day>\d{2})-(?<month>\d{2}) (?<time>\d{2}:\d{2}:\d{2}\.\d{3})\|(?<level>[A-Za-z]+) *\|(?<area>[^:]*):(?<message>.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex PlayniteLine();
}

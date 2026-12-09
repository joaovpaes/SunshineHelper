using System.Globalization;
using SunshineHelper.Application.Session;

namespace SunshineHelper.Application.Diagnostics;

/// <summary>One session as the "session summary" line (M19c) tells it.</summary>
public sealed record SessionSummaryLine(
    DateTime Time,
    string Device,
    string Profile,
    long DurationSeconds,
    string Applied,
    string Reverted,
    string Reboot)
{
    /// <summary>True when the PC may still hold the session's changes (P2).</summary>
    public bool NotFullyRestored => Reverted is "incomplete" or "failed";
}

/// <summary>Finds the session summary lines among the app's entries (E43). Reads by event code and,
/// for logs written before the code existed, by the area and the start of the message.</summary>
public static class SessionSummaryReading
{
    public static List<SessionSummaryLine> Read(IEnumerable<DiagnosticEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        List<SessionSummaryLine> lines = [];
        foreach (DiagnosticEntry entry in entries)
        {
            bool match = entry.EventId == DiagnosticEvents.SessionSummary.Id
                || (entry.EventId == 0
                    && string.Equals(entry.Area, "orchestrator", StringComparison.Ordinal)
                    && entry.Message.StartsWith(SessionSummary.Prefix, StringComparison.Ordinal));
            if (!match)
            {
                continue;
            }

            string duration = Field(entry.Message, "duration_s");
            string applied = Field(entry.Message, "applied");
            string reverted = Field(entry.Message, "reverted");
            if (!long.TryParse(duration, NumberStyles.None, CultureInfo.InvariantCulture, out long seconds)
                || applied.Length == 0
                || reverted.Length == 0)
            {
                continue;
            }

            lines.Add(new SessionSummaryLine(
                entry.Time, Field(entry.Message, "device"), Field(entry.Message, "profile"), seconds, applied, reverted, Field(entry.Message, "reboot")));
        }

        return lines;
    }

    private static string Field(string message, string name)
    {
        string key = name + "=";
        int at = message.IndexOf(key, StringComparison.Ordinal);
        if (at < 0)
        {
            return string.Empty;
        }

        int from = at + key.Length;
        int to = message.IndexOf(';', from);
        return (to < 0 ? message[from..] : message[from..to]).Trim();
    }
}

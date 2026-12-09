using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using SunshineHelper.Domain.Diagnostics;

namespace SunshineHelper.Application.Diagnostics;

/// <summary>Everything a v2 diagnostic package is made of, already collected.</summary>
public sealed record DiagnosticPackageInput
{
    public required DateTimeOffset GeneratedAt { get; init; }

    public required string AppVersion { get; init; }

    public required string OsVersion { get; init; }

    public required DiagnosticWindow Window { get; init; }

    /// <summary>Why it was made ("--diagnose", what the user typed...).</summary>
    public string? Reason { get; init; }

    public IReadOnlyList<DiagnosticSourceResult> Sources { get; init; } = [];

    /// <summary>Hidden wherever they appear (ADR 0038, P11).</summary>
    public string? MachineName { get; init; }

    public string? UserName { get; init; }
}

/// <summary>
/// Builds the text of the v2 diagnostic package (ADR 0038): header, summary, environment,
/// one timeline for all sources, warning and error excerpts with context, state and the
/// collection warnings. Each section has a line limit so the file stays readable and under
/// <see cref="MaxBytes"/>; the whole text is redacted at the end. Pure: no disk, no clock.
/// </summary>
public static partial class DiagnosticPackageBuilder
{
    public const int FormatVersion = 2;
    public const int MaxBytes = 200 * 1024;
    public const int TimelineLimit = 300;
    public const int ExcerptLimitPerSource = 80;
    public const int EnvironmentLimit = 40;
    public const int StateLimit = 40;
    public const int ExcerptContext = 5;
    public const int TopSignatures = 5;
    public const int SessionsShown = 5;
    private const int MessageLimit = 300;

    public static string Build(DiagnosticPackageInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        List<string> warnings = [.. input.Sources.SelectMany(source => source.Warnings.Select(w => source.Name + ": " + w))];
        var text = new StringBuilder();

        Line(text, "# SunshineHelper diagnostic package");
        Line(text, Invariant($"Format: {FormatVersion} · App: {input.AppVersion} · Windows: {input.OsVersion}"));
        Line(text, Invariant($"Generated: {input.GeneratedAt:yyyy-MM-dd HH:mm:ss} (UTC{input.GeneratedAt:zzz}); every time below is in this zone"));
        Line(text, Invariant($"Window: {input.Window.From:yyyy-MM-dd HH:mm:ss} to {input.Window.To:yyyy-MM-dd HH:mm:ss}"));
        Line(text, "Reason: " + (string.IsNullOrWhiteSpace(input.Reason) ? "(none)" : input.Reason.Trim()));
        Line(text, "Privacy: IPs, MACs, pairing keys, passwords, tokens, the PC name and the Windows user were replaced by placeholders. Read before sharing.");

        Section(text, "1 · Summary");
        Summary(text, input.Sources);

        Section(text, "2 · Environment");
        Limited(text, [.. input.Sources.SelectMany(source => source.Environment)], EnvironmentLimit, "environment", warnings);

        // Over midnight the time alone is ambiguous: the day goes in front.
        string timeFormat = input.Window.From.Date == input.Window.To.Date ? "HH:mm:ss.fff" : "MM-dd HH:mm:ss.fff";
        var timeline = Grouped([.. input.Sources.SelectMany(source => source.Entries).OrderBy(entry => entry.Time)]);
        Section(text, Invariant($"3 · Timeline ({Math.Min(timeline.Count, TimelineLimit)} of {timeline.Count} lines)"));
        if (timeline.Count > TimelineLimit)
        {
            warnings.Add(Invariant($"timeline: cut to the last {TimelineLimit} of {timeline.Count} lines"));
            timeline = timeline.GetRange(timeline.Count - TimelineLimit, TimelineLimit);
        }

        Fenced(text, timeline.Select(line => Format(line.Entry, timeFormat) + Repeats(line.Count)).ToList(), "(nothing in the window)");

        Section(text, "4 · Excerpts (warnings and errors with context)");
        foreach (var source in input.Sources.Where(source => source.Entries.Count > 0))
        {
            Line(text, "### " + source.Name);
            Fenced(text, Excerpt(source.Entries, source.Name, timeFormat, warnings), "(no warnings or errors)");
        }

        Section(text, "5 · State");
        Limited(text, [.. input.Sources.SelectMany(source => source.State)], StateLimit, "state", warnings);

        Section(text, "6 · Collection warnings");
        Limited(text, warnings, int.MaxValue, "warnings", []);

        string result = LogRedactor.RedactNames(text.ToString(), input.MachineName, input.UserName);
        return Cap(result);
    }

    /// <summary>What two lines that differ only in numbers or identifiers (ids, counts, times) share.</summary>
    public static string Signature(DiagnosticEntry entry) =>
        entry.Source + " · " + entry.Area + " · " + Digits().Replace(Identifiers().Replace(entry.Message, "#"), "#");

    private static void Summary(StringBuilder text, IReadOnlyList<DiagnosticSourceResult> sources)
    {
        foreach (var source in sources.Where(source => source.HasLog))
        {
            int errors = source.Entries.Count(e => e.Level == EntryLevel.Error);
            int warnings = source.Entries.Count(e => e.Level == EntryLevel.Warning);
            Line(text, Invariant($"- {source.Name}: {source.Entries.Count} lines, {errors} errors, {warnings} warnings"));
            if (source.Entries.Count == 0)
            {
                Line(text, Invariant($"  - hint: {source.Name} wrote nothing in the window (not running, other log path or log level too low?)"));
            }
        }

        Sessions(text, sources);

        var top = sources.SelectMany(s => s.Entries)
            .Where(e => e.Level >= EntryLevel.Warning)
            .GroupBy(Signature)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .Take(TopSignatures)
            .ToList();
        Line(text, top.Count == 0 ? "- No warnings or errors in the window." : "- Most frequent warnings and errors:");
        foreach (var group in top)
        {
            var first = group.First();
            Line(text, Invariant($"  - ×{group.Count()} {first.Level} {Cut(group.Key)}"));
        }
    }

    // E43: what the "session summary" line of each session says, newest last.
    private static void Sessions(StringBuilder text, IReadOnlyList<DiagnosticSourceResult> sources)
    {
        var app = sources.FirstOrDefault(source => source.Name == "app" && source.HasLog);
        if (app is null)
        {
            return;
        }

        var sessions = SessionSummaryReading.Read(app.Entries.OrderBy(entry => entry.Time));
        if (sessions.Count == 0)
        {
            Line(text, "- No session summary in the window (no stream ended in it, or the app closed before writing it).");
            return;
        }

        Line(text, sessions.Count > SessionsShown
            ? Invariant($"- Sessions in the window: {sessions.Count} (last {SessionsShown} shown)")
            : Invariant($"- Sessions in the window: {sessions.Count}"));
        foreach (var session in sessions.Skip(Math.Max(0, sessions.Count - SessionsShown)))
        {
            Line(text, Invariant($"  - {session.Time:MM-dd HH:mm:ss} · device={session.Device} · profile={session.Profile} · {session.DurationSeconds} s · applied={session.Applied} · reverted={session.Reverted} · reboot={session.Reboot}")
                + (session.NotFullyRestored ? " · PC not fully restored" : string.Empty));
        }
    }

    private static List<string> Excerpt(IReadOnlyList<DiagnosticEntry> entries, string sourceName, string timeFormat, List<string> warnings)
    {
        // Which lines to show: every warning or error and the context around it.
        var keep = new bool[entries.Count];
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].Level >= EntryLevel.Warning)
            {
                for (int j = Math.Max(0, i - ExcerptContext); j <= Math.Min(entries.Count - 1, i + ExcerptContext); j++)
                {
                    keep[j] = true;
                }
            }
        }

        List<string> lines = [];
        for (int i = 0; i < entries.Count; i++)
        {
            if (!keep[i])
            {
                continue;
            }

            if (i > 0 && !keep[i - 1] && lines.Count > 0)
            {
                lines.Add("…");
            }

            int repeats = 1;
            while (i + repeats < entries.Count && keep[i + repeats] && IsRepeat(entries[i], entries[i + repeats]))
            {
                repeats++;
            }

            lines.Add(Format(entries[i], timeFormat) + Repeats(repeats));
            i += repeats - 1;
        }

        if (lines.Count > ExcerptLimitPerSource)
        {
            warnings.Add(Invariant($"excerpts of {sourceName}: cut to the last {ExcerptLimitPerSource} of {lines.Count} lines"));
            lines = lines.GetRange(lines.Count - ExcerptLimitPerSource, ExcerptLimitPerSource);
        }

        return lines;
    }

    // Lines in a row that are the same problem take one line of the timeline.
    private static List<(DiagnosticEntry Entry, int Count)> Grouped(List<DiagnosticEntry> entries)
    {
        List<(DiagnosticEntry Entry, int Count)> lines = [];
        foreach (var entry in entries)
        {
            if (lines.Count > 0 && lines[^1].Entry.Source == entry.Source && IsRepeat(lines[^1].Entry, entry))
            {
                lines[^1] = (lines[^1].Entry, lines[^1].Count + 1);
            }
            else
            {
                lines.Add((entry, 1));
            }
        }

        return lines;
    }

    private static string Repeats(int count) => count == 1 ? string.Empty : Invariant($" (×{count} in a row)");

    // Warnings and errors that differ only in numbers are one problem; context lines must
    // stay apart unless they are exactly the same, or the context would be lost.
    private static bool IsRepeat(DiagnosticEntry first, DiagnosticEntry next) =>
        first.Level == next.Level
        && (first.Level >= EntryLevel.Warning
            ? Signature(first) == Signature(next)
            : first.Area == next.Area && first.Message == next.Message);

    private static string Format(DiagnosticEntry entry, string timeFormat) =>
        Invariant($"{entry.Time.ToString(timeFormat, CultureInfo.InvariantCulture)} · {entry.Source} · {entry.Level} · {(entry.Area.Length == 0 ? "-" : entry.Area)} · {Cut(entry.Message)}");

    private static string Cut(string text) => text.Length <= MessageLimit ? text : text[..MessageLimit] + "…";

    private static string Cap(string text)
    {
        if (Encoding.UTF8.GetByteCount(text) <= MaxBytes)
        {
            return text;
        }

        const string note = "\n(cut: the package passed the size limit)\n";
        int budget = MaxBytes - Encoding.UTF8.GetByteCount(note);
        int chars = Math.Min(text.Length, budget);
        while (Encoding.UTF8.GetByteCount(text.AsSpan(0, chars)) > budget)
        {
            chars -= 1024;
        }

        return text[..chars] + note;
    }

    private static void Limited(StringBuilder text, List<string> lines, int limit, string what, List<string> warnings)
    {
        if (lines.Count == 0)
        {
            Line(text, "(none)");
            return;
        }

        foreach (string line in lines.Take(limit))
        {
            Line(text, "- " + line);
        }

        if (lines.Count > limit)
        {
            warnings.Add(Invariant($"{what}: cut to {limit} of {lines.Count} lines"));
        }
    }

    private static void Fenced(StringBuilder text, List<string> lines, string whenEmpty)
    {
        if (lines.Count == 0)
        {
            Line(text, whenEmpty);
            return;
        }

        Line(text, "```");
        lines.ForEach(line => Line(text, line));
        Line(text, "```");
    }

    private static void Section(StringBuilder text, string title)
    {
        text.Append('\n');
        Line(text, "## " + title);
    }

    private static string Invariant(FormattableString value) => value.ToString(CultureInfo.InvariantCulture);

    // Always "\n", so the package looks the same wherever it was built.
    private static void Line(StringBuilder text, string line) => text.Append(line).Append('\n');

    [GeneratedRegex(@"[0-9a-fA-F]{8}(?:-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}", RegexOptions.CultureInvariant)]
    private static partial Regex Identifiers();

    [GeneratedRegex(@"\d+", RegexOptions.CultureInvariant)]
    private static partial Regex Digits();
}

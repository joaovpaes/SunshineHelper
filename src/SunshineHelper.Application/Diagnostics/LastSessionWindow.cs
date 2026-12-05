using System.Globalization;

namespace SunshineHelper.Application.Diagnostics;

/// <summary>The window a package covers and how it was chosen (for the header).</summary>
public sealed record DiagnosticWindowChoice(DiagnosticWindow Window, string Description);

/// <summary>When a session reached the app and, if it already did, when it was over.</summary>
public sealed record SessionSpan(DateTime Start, DateTime? End);

/// <summary>
/// Without <c>--horas</c> a package covers the last session the app was asked to start
/// (ADR 0038): until a while after its end, or until now while it goes on. Stopping there keeps
/// what happened since from pushing the session out of the timeline. With no session in the
/// last week, the default number of hours.
/// </summary>
public static class LastSessionWindow
{
    /// <summary>What happened just before the session is often its cause.</summary>
    public static readonly TimeSpan Lead = TimeSpan.FromMinutes(2);

    /// <summary>The restore and what it leaves behind take a while after the end.</summary>
    public static readonly TimeSpan Tail = TimeSpan.FromMinutes(10);

    private const string Channel = "channel";
    private const string StartMessage = "request received: op 'session-start'";
    private const string StartedMessage = "request answered: op 'session-start'";
    private const string EndMessage = "request answered: op 'session-end'";
    private const string Orchestrator = "orchestrator";
    private const string RestoreMessage = "restore start:";

    /// <summary>The last session in the lines of <c>app.log</c>; null when there is none.</summary>
    public static SessionSpan? Find(IEnumerable<DiagnosticEntry> appEntries)
    {
        SessionSpan? last = null;

        // A restore before the start is answered is the previous session being cleared away.
        bool started = false;
        foreach (var entry in appEntries)
        {
            if (Is(entry, Channel, StartMessage))
            {
                last = new SessionSpan(entry.Time, null);
                started = false;
            }
            else if (Is(entry, Channel, StartedMessage))
            {
                started = true;
            }
            else if (last is { End: null } && (Is(entry, Channel, EndMessage) || (started && Is(entry, Orchestrator, RestoreMessage))))
            {
                // Without a session-end (Sunshine died, the PC restarted) the restore ends it.
                last = last with { End = entry.Time };
            }
        }

        return last;
    }

    private static bool Is(DiagnosticEntry entry, string area, string start) =>
        entry.Area == area && entry.Message.StartsWith(start, StringComparison.Ordinal);

    public static DiagnosticWindowChoice Choose(int? hours, SessionSpan? lastSession, DateTime now)
    {
        if (hours is { } asked)
        {
            return new(new DiagnosticWindow(now.AddHours(-asked), now), string.Create(CultureInfo.InvariantCulture, $"--horas {asked}"));
        }

        if (lastSession is { } session && session.Start <= now && now - session.Start <= TimeSpan.FromHours(DiagnoseRequest.MaxHours))
        {
            DateTime to = session.End is { } end && end + Tail < now ? end + Tail : now;
            return new(new DiagnosticWindow(session.Start - Lead, to), "last session");
        }

        return new(
            new DiagnosticWindow(now.AddHours(-DiagnoseRequest.DefaultHours), now),
            string.Create(CultureInfo.InvariantCulture, $"no session in the last week: last {DiagnoseRequest.DefaultHours} h"));
    }
}

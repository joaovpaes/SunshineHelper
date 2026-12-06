using System.Globalization;
using System.Text;

namespace SunshineHelper.Application.Diagnostics;

/// <summary>What the app measured in one session, from the lines of <c>app.log</c>.</summary>
/// <param name="Duration">Start to end; to <c>now</c> while the session goes on.</param>
/// <param name="Pauses">Pause result of each opening (the word before the reason), with its count.</param>
public sealed record SessionTotals(
    TimeSpan Duration,
    int Opens,
    int GotFront,
    int NotInFront,
    int FrontUnknown,
    IReadOnlyDictionary<string, int> Pauses,
    int Warnings,
    int Errors);

/// <summary>
/// Self-check of a session (ROADMAP T1, ADR 0037): sums what the app already logs (the open report
/// of Q0, warnings and errors) so the tester only confirms what no tool measures. It only reads
/// log lines already written, so it adds nothing to the overlay's path.
/// </summary>
public static class SessionReport
{
    public const string FileName = "relatorio-sessao.md";

    private const string OpenPrefix = "open report:";

    public static SessionTotals Summarize(IEnumerable<DiagnosticEntry> appEntries, SessionSpan span, DateTime? now = null)
    {
        ArgumentNullException.ThrowIfNull(appEntries);
        ArgumentNullException.ThrowIfNull(span);

        DateTime end = span.End ?? now ?? DateTime.Now;
        int opens = 0, front = 0, notFront = 0, unknown = 0, warnings = 0, errors = 0;
        Dictionary<string, int> pauses = new(StringComparer.Ordinal);

        foreach (var entry in appEntries)
        {
            if (entry.Time < span.Start || entry.Time > end)
            {
                continue;
            }

            if (string.Equals(entry.Area, "overlay", StringComparison.Ordinal) && entry.Message.StartsWith(OpenPrefix, StringComparison.Ordinal))
            {
                opens++;
                switch (Field(entry.Message, "got-front"))
                {
                    case "yes": front++; break;
                    case "no": notFront++; break;
                    default: unknown++; break;
                }

                string pause = Field(entry.Message, "pause").Split(' ', 2)[0];
                if (pause.Length > 0)
                {
                    pauses[pause] = pauses.GetValueOrDefault(pause) + 1;
                }
            }
            else if (entry.Level == EntryLevel.Warning)
            {
                warnings++;
            }
            else if (entry.Level == EntryLevel.Error)
            {
                errors++;
            }
        }

        return new SessionTotals(end - span.Start, opens, front, notFront, unknown, pauses, warnings, errors);
    }

    public static string ToMarkdown(SessionTotals totals, SessionSpan span)
    {
        ArgumentNullException.ThrowIfNull(totals);
        ArgumentNullException.ThrowIfNull(span);

        var inv = CultureInfo.InvariantCulture;
        var text = new StringBuilder();
        text.AppendLine("# Relatório da sessão");
        text.AppendLine();
        text.AppendLine(inv, $"- Início: {span.Start:yyyy-MM-dd HH:mm:ss}");
        text.AppendLine(inv, $"- Fim: {(span.End is { } end ? end.ToString("yyyy-MM-dd HH:mm:ss", inv) : "em andamento")}");
        text.AppendLine(inv, $"- Duração: {(int)totals.Duration.TotalMinutes} min");
        text.AppendLine(inv, $"- Aberturas do overlay: {totals.Opens}");
        text.AppendLine(inv, $"- Janela da frente: {totals.GotFront} sim, {totals.NotInFront} não, {totals.FrontUnknown} desconhecida");
        text.AppendLine("- Pausa do jogo:");
        foreach (var (result, count) in totals.Pauses.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            text.AppendLine(inv, $"  - {result}: {count}");
        }

        text.AppendLine(inv, $"- Avisos: {totals.Warnings} · Erros: {totals.Errors}");
        return text.ToString();
    }

    /// <summary>The value after <c>name=</c> up to the next <c>;</c>; empty when absent.</summary>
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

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
    int Errors,
    SessionCostTotals? Cost = null,
    string? VirtualGamepad = null);

/// <summary>What the session cost (ROADMAP PF2): the samples of <see cref="CostSampler"/>, the
/// time to open the overlay and the time to apply the profile. Null when nothing was measured.</summary>
public sealed record SessionCostTotals(
    int Samples,
    double CpuAverage,
    double CpuPeak,
    double MemoryPeakMb,
    int OpenTimed,
    double OpenAverageMs,
    int OpenMaxMs,
    int? ApplyMs);

/// <summary>
/// Self-check of a session (ROADMAP T1, ADR 0037): sums what the app already logs (the open report
/// of Q0, warnings and errors) so the tester only confirms what no tool measures. It only reads
/// log lines already written, so it adds nothing to the overlay's path.
/// </summary>
public static class SessionReport
{
    public const string FileName = "relatorio-sessao.md";

    private const string OpenPrefix = "open report:";
    private const string StartAnswered = "request answered: op 'session-start'";
    private const string VirtualGamepadPrefix = "virtual controller: ";

    // ADR 0043: the budget the report compares with.
    private const double CpuAverageBudget = 0.5;
    private const double CpuPeakBudget = 2;
    private const int OpenBudgetMs = 150;
    private const int ApplyBudgetMs = 10_000;

    public static SessionTotals Summarize(IEnumerable<DiagnosticEntry> appEntries, SessionSpan span, DateTime? now = null)
    {
        ArgumentNullException.ThrowIfNull(appEntries);
        ArgumentNullException.ThrowIfNull(span);

        DateTime end = span.End ?? now ?? DateTime.Now;
        int opens = 0, front = 0, notFront = 0, unknown = 0, warnings = 0, errors = 0;
        Dictionary<string, int> pauses = new(StringComparer.Ordinal);
        int samples = 0, openTimed = 0, openMax = 0;
        double cpuSum = 0, cpuPeak = 0, memoryPeak = 0;
        long openSum = 0;
        int? applyMs = null;
        string? virtualGamepad = null;

        foreach (var entry in appEntries)
        {
            // CT1: the check logs only when its answer changes, so the one in force may be from
            // before the session started.
            if (entry.Time <= end
                && (entry.EventId == DiagnosticEvents.VirtualGamepadOk.Id || entry.EventId == DiagnosticEvents.VirtualGamepadProblem.Id))
            {
                virtualGamepad = entry.Message.StartsWith(VirtualGamepadPrefix, StringComparison.Ordinal)
                    ? entry.Message[VirtualGamepadPrefix.Length..]
                    : entry.Message;
                continue;
            }

            if (entry.Time < span.Start || entry.Time > end)
            {
                continue;
            }

            if (Is(entry, DiagnosticEvents.OverlayOpenReport, "overlay", OpenPrefix))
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

                if (int.TryParse(Field(entry.Message, "open-ms"), NumberStyles.None, CultureInfo.InvariantCulture, out int openMs))
                {
                    openTimed++;
                    openSum += openMs;
                    openMax = Math.Max(openMax, openMs);
                }
            }
            else if (Is(entry, DiagnosticEvents.CostSample, CostSampler.Area, CostSampler.LinePrefix))
            {
                if (double.TryParse(Field(entry.Message, "cpu"), NumberStyles.Float, CultureInfo.InvariantCulture, out double cpu)
                    && double.TryParse(Field(entry.Message, "mem-mb"), NumberStyles.Float, CultureInfo.InvariantCulture, out double memory))
                {
                    samples++;
                    cpuSum += cpu;
                    cpuPeak = Math.Max(cpuPeak, cpu);
                    memoryPeak = Math.Max(memoryPeak, memory);
                }
            }
            else if (Is(entry, DiagnosticEvents.SessionStartAnswered, "channel", StartAnswered))
            {
                applyMs = ElapsedMs(entry.Message) ?? applyMs;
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

        SessionCostTotals? cost = samples == 0 && openTimed == 0 && applyMs is null
            ? null
            : new SessionCostTotals(
                samples,
                samples == 0 ? 0 : cpuSum / samples,
                cpuPeak,
                memoryPeak,
                openTimed,
                openTimed == 0 ? 0 : (double)openSum / openTimed,
                openMax,
                applyMs);

        return new SessionTotals(end - span.Start, opens, front, notFront, unknown, pauses, warnings, errors, cost, virtualGamepad);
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
        text.AppendLine(totals.VirtualGamepad switch
        {
            null => "- Controle virtual: não conferido",
            { } line when line.EndsWith(" · ok", StringComparison.Ordinal) => "- Controle virtual: ok",
            { } line => "- Controle virtual: problema (" + line + ")",
        });
        if (totals.Cost is { } cost)
        {
            AppendCost(text, cost);
        }

        return text.ToString();
    }

    private static void AppendCost(StringBuilder text, SessionCostTotals cost)
    {
        var br = CultureInfo.GetCultureInfo("pt-BR");
        text.AppendLine();
        text.AppendLine("## Custo");
        if (cost.Samples > 0)
        {
            text.AppendLine(br, $"- CPU média: {cost.CpuAverage:F2}%{Over(cost.CpuAverage > CpuAverageBudget, "0,5%")}");
            text.AppendLine(br, $"- CPU pico: {cost.CpuPeak:F2}%{Over(cost.CpuPeak > CpuPeakBudget, "2%")}");
            text.AppendLine(br, $"- Memória pico: {cost.MemoryPeakMb:F0} MB");
        }

        if (cost.OpenTimed > 0)
        {
            text.AppendLine(br, $"- Abrir o overlay: média {cost.OpenAverageMs:F0} ms, maior {cost.OpenMaxMs} ms ({cost.OpenTimed} medidas){Over(cost.OpenMaxMs > OpenBudgetMs, "150 ms")}");
        }

        if (cost.ApplyMs is { } apply)
        {
            text.AppendLine(br, $"- Aplicar o perfil: {apply} ms{Over(apply > ApplyBudgetMs, "10 s")}");
        }
    }

    /// <summary>The number in "elapsed N ms" of the channel's answer; null when absent ("elapsed -").</summary>
    private static int? ElapsedMs(string message)
    {
        const string key = "elapsed ";
        int at = message.LastIndexOf(key, StringComparison.Ordinal);
        if (at < 0)
        {
            return null;
        }

        string rest = message[(at + key.Length)..];
        int end = rest.IndexOf(' ', StringComparison.Ordinal);
        return int.TryParse(end < 0 ? rest : rest[..end], NumberStyles.None, CultureInfo.InvariantCulture, out int ms) ? ms : null;
    }

    /// <summary>The line is this event: by its code (M19) or, for a line written without one, by the
    /// old area and phrase.</summary>
    private static bool Is(DiagnosticEntry entry, DiagnosticEvent logEvent, string legacyArea, string legacyPrefix) =>
        entry.EventId == logEvent.Id
        || (entry.EventId == 0
            && string.Equals(entry.Area, legacyArea, StringComparison.Ordinal)
            && entry.Message.StartsWith(legacyPrefix, StringComparison.Ordinal));

    private static string Over(bool over, string budget) => over ? $" (acima do orçamento de {budget})" : string.Empty;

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

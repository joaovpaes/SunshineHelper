using Shouldly;
using SunshineHelper.Application.Diagnostics;
using Xunit;

namespace SunshineHelper.Application.Tests.Diagnostics;

public class SessionReportTests
{
    private static readonly SessionSpan _span = new(new DateTime(2026, 12, 6, 20, 0, 0), new DateTime(2026, 12, 6, 20, 30, 0));

    private static DiagnosticEntry App(string line) => DiagnosticLogParsers.ParseAppLine(line).ShouldNotBeNull();

    private static DiagnosticEntry Open(string time, string gotFront, string pause) =>
        App($"2026-12-06 {time}.000 [INFO] overlay: open report: focus=ok; before='game'; 100ms='game'; 300ms=overlay; got-front={gotFront}; pause={pause}");

    [Fact]
    public void Summarize_soma_aberturas_foco_e_pausa_so_dentro_da_sessao()
    {
        DiagnosticEntry[] entries =
        [
            Open("19:00:00", "no", "Paused"),
            Open("20:05:00", "yes", "Paused"),
            Open("20:10:00", "yes", "Disabled"),
            Open("20:15:00", "no", "NoTarget (nothing in front)"),
            Open("20:20:00", "unknown", "Paused"),
            App("2026-12-06 20:21:00.000 [WARNING] overlay: something odd"),
            App("2026-12-06 20:22:00.000 [ERROR] orchestrator: failed"),
            Open("21:00:00", "no", "Paused"),
        ];

        var totals = SessionReport.Summarize(entries, _span);

        totals.Opens.ShouldBe(4);
        totals.GotFront.ShouldBe(2);
        totals.NotInFront.ShouldBe(1);
        totals.FrontUnknown.ShouldBe(1);
        totals.Pauses.ShouldBe(new Dictionary<string, int> { ["Paused"] = 2, ["Disabled"] = 1, ["NoTarget"] = 1 });
        totals.Warnings.ShouldBe(1);
        totals.Errors.ShouldBe(1);
        totals.Duration.ShouldBe(TimeSpan.FromMinutes(30));
    }

    [Fact]
    public void Summarize_sessao_sem_abertura_zera_tudo()
    {
        var totals = SessionReport.Summarize([], _span);

        totals.Opens.ShouldBe(0);
        totals.Pauses.ShouldBeEmpty();
    }

    [Fact]
    public void ToMarkdown_traz_cabecalho_contagens_e_sessao_aberta()
    {
        var totals = SessionReport.Summarize([Open("20:05:00", "yes", "Paused")], _span with { End = null }, new DateTime(2026, 12, 6, 20, 10, 0));

        string text = SessionReport.ToMarkdown(totals, _span with { End = null });

        text.ShouldContain("# Relatório da sessão");
        text.ShouldContain("2026-12-06 20:00:00");
        text.ShouldContain("em andamento");
        text.ShouldContain("Aberturas do overlay: 1");
        text.ShouldContain("Janela da frente: 1 sim, 0 não, 0 desconhecida");
        text.ShouldContain("Paused: 1");
    }
}

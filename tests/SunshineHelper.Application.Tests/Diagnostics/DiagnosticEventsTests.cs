using Shouldly;
using SunshineHelper.Application.Diagnostics;
using Xunit;

namespace SunshineHelper.Application.Tests.Diagnostics;

/// <summary>M19a (ADR 0044, addendum of 2026-12-09): the event codes, the line format and the report that reads them.</summary>
public class DiagnosticEventsTests
{
    private static readonly SessionSpan _span = new(new DateTime(2026, 12, 6, 20, 0, 0), new DateTime(2026, 12, 6, 20, 30, 0));

    private static DiagnosticEntry App(string line) => DiagnosticLogParsers.ParseAppLine(line).ShouldNotBeNull();

    [Fact]
    public void Catalogo_tem_codigos_e_nomes_unicos_dentro_das_faixas_das_areas()
    {
        var all = DiagnosticEvents.All;

        all.Select(e => e.Id).Distinct().Count().ShouldBe(all.Count);
        all.Select(e => e.Name).Distinct(StringComparer.Ordinal).Count().ShouldBe(all.Count);
        all.ShouldAllBe(e => e.Id >= 1000 && e.Id <= 9999 && e.Name.Length > 0);
    }

    [Fact]
    public void Eventos_de_pausa_e_de_fechar_jogo_ficam_nas_faixas_3xxx_e_4xxx()
    {
        var all = DiagnosticEvents.All;

        all.Where(e => e.Name.StartsWith("pause", StringComparison.Ordinal) || e.Name.StartsWith("launcher-", StringComparison.Ordinal) || e.Name.StartsWith("resume", StringComparison.Ordinal))
            .ShouldAllBe(e => e.Id / 1000 == 3);
        all.Where(e => e.Name.StartsWith("close-", StringComparison.Ordinal) || e.Name.StartsWith("quit-", StringComparison.Ordinal))
            .ShouldAllBe(e => e.Id / 1000 == 4);
    }

    [Theory]
    [InlineData("request-", 1)]
    [InlineData("in-process-", 1)]
    [InlineData("controller", 2)]
    [InlineData("combo-", 2)]
    [InlineData("front-", 2)]
    [InlineData("audio-", 5)]
    [InlineData("launch-", 6)]
    [InlineData("game-name-", 6)]
    [InlineData("watchdog-", 7)]
    [InlineData("trigger-", 7)]
    [InlineData("sunshine-", 7)]
    [InlineData("devices-", 8)]
    [InlineData("window-", 8)]
    [InlineData("app-", 9)]
    [InlineData("problem-", 9)]
    public void Eventos_das_demais_areas_ficam_na_faixa_da_area(string namePrefix, int thousands)
    {
        var matching = DiagnosticEvents.All.Where(e => e.Name.StartsWith(namePrefix, StringComparison.Ordinal)).ToList();

        matching.ShouldNotBeEmpty();
        matching.ShouldAllBe(e => e.Id / 1000 == thousands);
    }

    [Fact]
    public async Task Arquivo_de_aparelhos_invalido_grava_o_evento_devices_invalid()
    {
        var store = new Settings.FakeSettingsFileStore();
        store.Seed("devices.json", "{ not json");
        var log = new Session.ListDiagnosticLog();
        using var registry = new Application.Devices.DeviceRegistry(store, "devices.json", log: log);

        await registry.LoadAsync(TestContext.Current.CancellationToken);

        log.Events.ShouldBe([DiagnosticEvents.DevicesInvalid]);
    }

    [Fact]
    public void ParseAppLine_le_o_codigo_de_evento_depois_da_area()
    {
        var entry = App("2026-12-06 20:05:00.000 [INFO] overlay#2001: open report: focus=ok");

        entry.Area.ShouldBe("overlay");
        entry.EventId.ShouldBe(2001);
        entry.Message.ShouldBe("open report: focus=ok");
    }

    [Fact]
    public void ParseAppLine_sem_codigo_continua_valendo_com_codigo_zero()
    {
        var entry = App("2026-12-06 20:05:00.000 [INFO] overlay: opened");

        entry.Area.ShouldBe("overlay");
        entry.EventId.ShouldBe(0);
    }

    [Fact]
    public void Relatorio_acha_a_abertura_pelo_codigo_mesmo_com_o_texto_mudado()
    {
        var totals = SessionReport.Summarize(
            [App($"2026-12-06 20:05:00.000 [INFO] overlay#{DiagnosticEvents.OverlayOpenReport.Id}: report v2 got-front=yes; pause=Paused")],
            _span);

        totals.Opens.ShouldBe(1);
        totals.GotFront.ShouldBe(1);
    }

    [Fact]
    public void Relatorio_continua_lendo_a_linha_antiga_sem_codigo()
    {
        var totals = SessionReport.Summarize(
            [App("2026-12-06 20:05:00.000 [INFO] overlay: open report: focus=ok; got-front=no; pause=Paused")],
            _span);

        totals.Opens.ShouldBe(1);
        totals.NotInFront.ShouldBe(1);
    }

    [Fact]
    public void Relatorio_le_amostra_de_custo_e_resposta_de_inicio_pelo_codigo()
    {
        var totals = SessionReport.Summarize(
            [
                App($"2026-12-06 20:01:00.000 [INFO] channel#{DiagnosticEvents.SessionStartAnswered.Id}: answered, elapsed 1234 ms"),
                App($"2026-12-06 20:02:00.000 [INFO] perf#{DiagnosticEvents.CostSample.Id}: cpu=0.40; mem-mb=80.0"),
            ],
            _span);

        var cost = totals.Cost.ShouldNotBeNull();
        cost.ApplyMs.ShouldBe(1234);
        cost.Samples.ShouldBe(1);
        cost.CpuAverage.ShouldBe(0.40, 0.001);
    }

    [Fact]
    public void Write_com_evento_na_interface_padrao_cai_no_write_sem_codigo()
    {
        var log = new RecordingLog();

        ((IDiagnosticLog)log).Write(DiagnosticLevel.Info, "overlay", DiagnosticEvents.OverlayOpenReport, "x");

        log.Lines.ShouldBe(["overlay|x"]);
    }

    private sealed class RecordingLog : IDiagnosticLog
    {
        public List<string> Lines { get; } = [];

        public void Write(DiagnosticLevel level, string area, string message) => Lines.Add(area + "|" + message);
    }
}

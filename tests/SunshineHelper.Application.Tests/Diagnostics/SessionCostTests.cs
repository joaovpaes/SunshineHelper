using Shouldly;
using SunshineHelper.Application.Diagnostics;
using Xunit;

namespace SunshineHelper.Application.Tests.Diagnostics;

public class SessionCostTests
{
    private static readonly SessionSpan _span = new(new DateTime(2026, 12, 6, 20, 0, 0), new DateTime(2026, 12, 6, 20, 30, 0));

    private static DiagnosticEntry App(string line) => DiagnosticLogParsers.ParseAppLine(line).ShouldNotBeNull();

    private static DiagnosticEntry Cost(string time, string cpu, string mem) =>
        App($"2026-12-06 {time}.000 [INFO] perf: {CostSampler.Describe(double.Parse(cpu, System.Globalization.CultureInfo.InvariantCulture), double.Parse(mem, System.Globalization.CultureInfo.InvariantCulture))}");

    [Fact]
    public void CpuPercent_divide_o_tempo_de_cpu_pelo_tempo_e_pelos_nucleos()
    {
        // 1 s of CPU in 10 s on 8 cores = 1.25% of the whole machine.
        double cpu = CostSampler.CpuPercent(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(10), 8);

        cpu.ShouldBe(1.25, 0.0001);
    }

    [Fact]
    public void CpuPercent_sem_tempo_decorrido_da_zero()
    {
        CostSampler.CpuPercent(TimeSpan.FromSeconds(1), TimeSpan.Zero, 8).ShouldBe(0);
    }

    [Fact]
    public void Describe_usa_ponto_decimal_independente_da_cultura()
    {
        CostSampler.Describe(0.126, 85.04).ShouldBe("cost sample: cpu=0.13; mem-mb=85.0");
    }

    [Fact]
    public void Sample_escreve_uma_linha_com_a_diferenca_desde_a_leitura_anterior()
    {
        var log = new ListLog();
        var time = new SunshineHelper.Application.Tests.Settings.FakeTimeProvider(new DateTimeOffset(2026, 12, 6, 20, 0, 0, TimeSpan.Zero));
        var readings = new Queue<ProcessReading>([
            new ProcessReading(TimeSpan.FromSeconds(10), 100L * 1024 * 1024),
            new ProcessReading(TimeSpan.FromSeconds(11), 90L * 1024 * 1024),
        ]);
        var sampler = new CostSampler(() => readings.Dequeue(), log, time, cores: 4);

        sampler.Reset();
        time.Now = time.Now.AddSeconds(10);
        sampler.Sample();

        log.Lines.ShouldBe(["perf|cost sample: cpu=2.50; mem-mb=90.0"]);
    }

    [Fact]
    public void Summarize_traz_media_e_pico_de_cpu_pico_de_memoria_e_tempos()
    {
        DiagnosticEntry[] entries =
        [
            Cost("19:59:00", "9.0", "999.0"),
            Cost("20:01:00", "0.2", "80.0"),
            Cost("20:02:00", "0.4", "95.5"),
            Cost("20:03:00", "1.2", "90.0"),
            App("2026-12-06 20:00:05.000 [INFO] overlay: open report: focus=ok; before='g'; 100ms='g'; 300ms=overlay; got-front=yes; pause=Paused; open-ms=40"),
            App("2026-12-06 20:05:00.000 [INFO] overlay: open report: focus=ok; before='g'; 100ms='g'; 300ms=overlay; got-front=yes; pause=Paused; open-ms=120"),
            App("2026-12-06 20:06:00.000 [INFO] overlay: open report: focus=ok; before='g'; 100ms='g'; 300ms=overlay; got-front=yes; pause=Paused"),
            App("2026-12-06 20:00:03.000 [INFO] channel: request answered: op 'session-start', ok True, state 'Applied', profile 'p', elapsed 2300 ms"),
        ];

        var cost = SessionReport.Summarize(entries, _span).Cost.ShouldNotBeNull();

        cost.Samples.ShouldBe(3);
        cost.CpuAverage.ShouldBe(0.6, 0.0001);
        cost.CpuPeak.ShouldBe(1.2, 0.0001);
        cost.MemoryPeakMb.ShouldBe(95.5, 0.0001);
        cost.OpenTimed.ShouldBe(2);
        cost.OpenAverageMs.ShouldBe(80, 0.0001);
        cost.OpenMaxMs.ShouldBe(120);
        cost.ApplyMs.ShouldBe(2300);
    }

    [Fact]
    public void Summarize_sem_amostras_nem_tempos_nao_tem_custo()
    {
        SessionReport.Summarize([], _span).Cost.ShouldBeNull();
    }

    [Fact]
    public void ToMarkdown_marca_o_que_passa_do_orcamento()
    {
        var totals = SessionReport.Summarize(
            [Cost("20:01:00", "0.2", "80.0"), Cost("20:02:00", "2.5", "80.0")],
            _span);

        string text = SessionReport.ToMarkdown(totals, _span);

        text.ShouldContain("## Custo");
        text.ShouldContain("CPU média: 1,35%");
        text.ShouldContain("CPU pico: 2,50% (acima do orçamento de 2%)");
        text.ShouldContain("Memória pico: 80 MB");
    }

    private sealed class ListLog : IDiagnosticLog
    {
        public List<string> Lines { get; } = [];

        public void Write(DiagnosticLevel level, string area, string message) => Lines.Add(area + "|" + message);
    }
}

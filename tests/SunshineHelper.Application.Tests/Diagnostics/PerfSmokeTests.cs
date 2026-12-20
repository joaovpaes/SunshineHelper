using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Tests.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Diagnostics;

public class PerfSmokeTests
{
    [Theory]
    [InlineData(new string[0], null)]
    [InlineData(new[] { "--minimized" }, null)]
    [InlineData(new[] { "--perf-smoke" }, 60)]
    [InlineData(new[] { "--perf-smoke", "--minimized" }, 60)]
    [InlineData(new[] { "--minimized", "--PERF-SMOKE", "90" }, 90)]
    [InlineData(new[] { "--perf-smoke", "abc" }, 60)]
    [InlineData(new[] { "--perf-smoke", "-5" }, 60)]
    [InlineData(new[] { "--perf-smoke", "5" }, 20)]
    [InlineData(new[] { "--perf-smoke", "9999" }, 600)]
    public void Request_le_a_duracao(string[] args, int? expectedSeconds)
    {
        TimeSpan? parsed = PerfSmokeRequest.Parse(args);

        parsed.ShouldBe(expectedSeconds is null ? null : TimeSpan.FromSeconds(expectedSeconds.Value));
    }

    [Fact]
    public void Evaluate_dentro_do_orcamento_passa()
    {
        var result = PerfSmokeResult.Evaluate(0.05, 0.3, 80, samples: 9);

        result.Passed.ShouldBeTrue();
        result.Failures.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(0.2, 80, "cpu")]
    [InlineData(1.5, 80, "cpu")]
    [InlineData(0.05, 120, "memory")]
    [InlineData(0.05, 300, "memory")]
    public void Evaluate_acima_do_orcamento_falha_e_diz_qual(double cpu, double memory, string word)
    {
        var result = PerfSmokeResult.Evaluate(cpu, cpu, memory, samples: 9);

        result.Passed.ShouldBeFalse();
        result.Failures.ShouldHaveSingleItem().ShouldContain(word);
    }

    [Fact]
    public void Evaluate_sem_nenhuma_amostra_falha()
    {
        PerfSmokeResult.Evaluate(0, 0, 50, samples: 0).Passed.ShouldBeFalse();
    }

    [Fact]
    public void ToJson_tem_ordem_fixa_e_ponto_decimal()
    {
        string json = PerfSmokeResult.Evaluate(0.05, 0.3, 80.04, samples: 9).ToJson();

        json.ShouldBe("{\"passed\":true,\"avgCpuPercent\":0.050,\"peakCpuPercent\":0.300,\"peakMemoryMb\":80.0,\"samples\":9,\"windowCpuPercent\":[],\"budget\":{\"cpuPercent\":0.2,\"memoryMb\":120},\"failures\":[]}");
    }

    [Fact]
    public void ToJson_traz_os_motivos_da_falha()
    {
        string json = PerfSmokeResult.Evaluate(0.5, 0.5, 80, samples: 9).ToJson();

        json.ShouldContain("\"passed\":false");
        json.ShouldContain("average cpu 0.50%");
    }

    [Fact]
    public async Task Runner_ignora_o_aquecimento_e_mede_o_resto()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero));
        double cpuSeconds = 100; // start-up burst before the warm-up ends: must not count
        long memory = 90L * 1024 * 1024;
        int waits = 0;

        Task Wait(TimeSpan span, CancellationToken token)
        {
            time.Now = time.Now.Add(span);
            waits++;
            if (waits > 1)
            {
                cpuSeconds += 0.04 * span.TotalSeconds;
            }

            return Task.CompletedTask;
        }

        PerfSmokeResult result = await PerfSmokeRunner.RunAsync(
            () => new ProcessReading(TimeSpan.FromSeconds(cpuSeconds), memory),
            Wait,
            time,
            cores: 4,
            duration: TimeSpan.FromSeconds(60),
            CancellationToken.None);

        // 45 s measured, one sample every 5 s.
        result.Samples.ShouldBe(9);
        // 0.04 s of CPU per second on 4 cores = 1%.
        result.AverageCpuPercent.ShouldBe(1.0, 0.001);
        result.PeakCpuPercent.ShouldBe(1.0, 0.001);
        result.PeakMemoryMb.ShouldBe(90, 0.001);
        result.Passed.ShouldBeFalse();
    }

    [Fact]
    public async Task Runner_guarda_o_cpu_de_cada_janela_em_ordem()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero));
        double cpuSeconds = 0;
        int waits = 0;

        Task Wait(TimeSpan span, CancellationToken token)
        {
            time.Now = time.Now.Add(span);
            waits++;
            if (waits == 2)
            {
                cpuSeconds += 0.2; // only the first measured window works: 1% of 4 cores for 5 s
            }

            return Task.CompletedTask;
        }

        PerfSmokeResult result = await PerfSmokeRunner.RunAsync(
            () => new ProcessReading(TimeSpan.FromSeconds(cpuSeconds), 70L * 1024 * 1024),
            Wait,
            time,
            cores: 4,
            duration: TimeSpan.FromSeconds(30),
            CancellationToken.None);

        result.WindowCpuPercents.ShouldBe([1.0, 0.0, 0.0]);
        result.ToJson().ShouldContain("\"windowCpuPercent\":[1.000,0.000,0.000]");
    }

    [Fact]
    public async Task Runner_com_o_app_quieto_passa()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero));
        double cpuSeconds = 3;

        Task Wait(TimeSpan span, CancellationToken token)
        {
            time.Now = time.Now.Add(span);
            cpuSeconds += 0.0001 * span.TotalSeconds;
            return Task.CompletedTask;
        }

        PerfSmokeResult result = await PerfSmokeRunner.RunAsync(
            () => new ProcessReading(TimeSpan.FromSeconds(cpuSeconds), 70L * 1024 * 1024),
            Wait,
            time,
            cores: 4,
            duration: PerfSmokeRequest.DefaultDuration,
            CancellationToken.None);

        result.Passed.ShouldBeTrue();
    }

    [Fact]
    public async Task Runner_julga_pelos_ciclos_e_mostra_o_numero_do_relogio_ao_lado()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero));
        double cycleSeconds = 0;
        double timerSeconds = 0;

        Task Wait(TimeSpan span, CancellationToken token)
        {
            time.Now = time.Now.Add(span);
            cycleSeconds += 0.004 * span.TotalSeconds; // 0.1% of 4 cores
            timerSeconds += 0.012 * span.TotalSeconds; // 0.3%: the timer's luck must not fail the run
            return Task.CompletedTask;
        }

        PerfSmokeResult result = await PerfSmokeRunner.RunAsync(
            () => new ProcessReading(TimeSpan.FromSeconds(cycleSeconds), 70L * 1024 * 1024)
            {
                TimerCpuTime = TimeSpan.FromSeconds(timerSeconds),
            },
            Wait,
            time,
            cores: 4,
            duration: PerfSmokeRequest.DefaultDuration,
            CancellationToken.None);

        result.Passed.ShouldBeTrue();
        result.AverageCpuPercent.ShouldBe(0.1, 0.001);
        result.TimerCpuPercent.ShouldNotBeNull().ShouldBe(0.3, 0.001);
        result.ToJson().ShouldContain("\"timerCpuPercent\":0.300");
    }
}

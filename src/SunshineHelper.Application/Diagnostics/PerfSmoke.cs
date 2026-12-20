using System.Globalization;

namespace SunshineHelper.Application.Diagnostics;

/// <summary>The idle cost the app may have (ADR 0043, pilar P13): above it the smoke test fails.</summary>
public static class PerfBudget
{
    /// <summary>Idle CPU, as a share of the whole machine.</summary>
    public const double IdleCpuPercent = 0.2;

    /// <summary>Idle working set.</summary>
    public const double IdleMemoryMb = 120;
}

/// <summary>What the smoke test measured and whether it is inside the budget.</summary>
public sealed record PerfSmokeResult(
    double AverageCpuPercent,
    double PeakCpuPercent,
    double PeakMemoryMb,
    int Samples,
    IReadOnlyList<string> Failures)
{
    public bool Passed => Failures.Count == 0;

    /// <summary>CPU of each measured window, in order: tells a start-up tail from steady idle work
    /// (D-CI-CONSUMO-LIMITE). Diagnostic only; the verdict uses the average.</summary>
    public IReadOnlyList<double> WindowCpuPercents { get; init; } = [];

    /// <summary>The same average by the Windows timer (15.6 ms steps), to compare; null when not read.</summary>
    public double? TimerCpuPercent { get; init; }

    /// <summary>Budget check. No sample at all fails: a test that measured nothing proves nothing.</summary>
    public static PerfSmokeResult Evaluate(double averageCpu, double peakCpu, double peakMemoryMb, int samples)
    {
        var failures = new List<string>();
        if (samples <= 0)
        {
            failures.Add("no sample was taken");
        }

        if (averageCpu >= PerfBudget.IdleCpuPercent)
        {
            failures.Add(string.Create(CultureInfo.InvariantCulture, $"average cpu {averageCpu:F2}% is not below {PerfBudget.IdleCpuPercent:F1}%"));
        }

        if (peakMemoryMb >= PerfBudget.IdleMemoryMb)
        {
            failures.Add(string.Create(CultureInfo.InvariantCulture, $"memory {peakMemoryMb:F1} MB is not below {PerfBudget.IdleMemoryMb:F0} MB"));
        }

        return new PerfSmokeResult(averageCpu, peakCpu, peakMemoryMb, samples, failures);
    }

    /// <summary>The file the CI step reads; fixed order, dot as decimal separator.</summary>
    public string ToJson()
    {
        string failures = string.Join(",", Failures.Select(f => "\"" + f.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\""));
        string windows = string.Join(",", WindowCpuPercents.Select(w => w.ToString("F3", CultureInfo.InvariantCulture)));
        string timer = TimerCpuPercent is { } t ? string.Create(CultureInfo.InvariantCulture, $"\"timerCpuPercent\":{t:F3},") : string.Empty;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{{\"passed\":{(Passed ? "true" : "false")},\"avgCpuPercent\":{AverageCpuPercent:F3},\"peakCpuPercent\":{PeakCpuPercent:F3},\"peakMemoryMb\":{PeakMemoryMb:F1},\"samples\":{Samples},{timer}\"windowCpuPercent\":[{windows}],\"budget\":{{\"cpuPercent\":{PerfBudget.IdleCpuPercent:F1},\"memoryMb\":{PerfBudget.IdleMemoryMb:F0}}},\"failures\":[{failures}]}}");
    }
}

/// <summary>
/// <c>SunshineHelper.exe --perf-smoke [seconds]</c> (ROADMAP PF3, ADR 0043): the app runs idle, the
/// first seconds (start-up work) are not counted, and the rest is measured. The CI fails when the
/// idle budget is passed. Without the flag nothing changes.
/// </summary>
public static class PerfSmokeRequest
{
    public const string Flag = "--perf-smoke";

    public static readonly TimeSpan DefaultDuration = TimeSpan.FromSeconds(60);

    /// <summary>Time given to start-up (JIT, first window, first reads) before measuring.</summary>
    public static readonly TimeSpan WarmUp = TimeSpan.FromSeconds(15);

    public static readonly TimeSpan SampleInterval = TimeSpan.FromSeconds(5);

    /// <summary>The total time asked for, or null when the flag is absent. A missing or odd number
    /// means the default; a short one is raised so there is something to measure after the warm-up.</summary>
    public static TimeSpan? Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);

        for (int i = 0; i < args.Count; i++)
        {
            if (!string.Equals(args[i], Flag, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (i + 1 < args.Count
                && int.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out int seconds)
                && seconds > 0)
            {
                TimeSpan asked = TimeSpan.FromSeconds(Math.Min(seconds, 600));
                TimeSpan least = WarmUp + SampleInterval;
                return asked < least ? least : asked;
            }

            return DefaultDuration;
        }

        return null;
    }
}

/// <summary>Takes the readings of <see cref="PerfSmokeRequest"/> and returns the verdict.</summary>
public static class PerfSmokeRunner
{
    /// <param name="read">One reading of this process.</param>
    /// <param name="wait">Waits the given time (a fake in tests).</param>
    /// <param name="clock">Elapsed time between two readings.</param>
    public static async Task<PerfSmokeResult> RunAsync(
        Func<ProcessReading> read,
        Func<TimeSpan, CancellationToken, Task> wait,
        TimeProvider clock,
        int cores,
        TimeSpan duration,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(wait);
        ArgumentNullException.ThrowIfNull(clock);

        await wait(PerfSmokeRequest.WarmUp, cancellationToken).ConfigureAwait(false);

        ProcessReading first = read();
        ProcessReading previous = first;
        long firstAt = clock.GetTimestamp();
        long previousAt = firstAt;
        var windows = new List<double>();
        double peakMemory = first.WorkingSetBytes / 1048576.0;
        TimeSpan measured = duration - PerfSmokeRequest.WarmUp;

        for (TimeSpan done = TimeSpan.Zero; done < measured; done += PerfSmokeRequest.SampleInterval)
        {
            await wait(PerfSmokeRequest.SampleInterval, cancellationToken).ConfigureAwait(false);
            ProcessReading now = read();
            long at = clock.GetTimestamp();
            windows.Add(CostSampler.CpuPercent(now.CpuTime - previous.CpuTime, clock.GetElapsedTime(previousAt, at), cores));
            peakMemory = Math.Max(peakMemory, now.WorkingSetBytes / 1048576.0);
            previous = now;
            previousAt = at;
        }

        double average = CostSampler.CpuPercent(previous.CpuTime - first.CpuTime, clock.GetElapsedTime(firstAt, previousAt), cores);
        double peakCpu = windows.Count > 0 ? windows.Max() : 0;
        double? byTimer = first.TimerCpuTime is { } start && previous.TimerCpuTime is { } end
            ? CostSampler.CpuPercent(end - start, clock.GetElapsedTime(firstAt, previousAt), cores)
            : null;
        return PerfSmokeResult.Evaluate(average, peakCpu, peakMemory, windows.Count) with
        {
            WindowCpuPercents = windows,
            TimerCpuPercent = byTimer,
        };
    }
}

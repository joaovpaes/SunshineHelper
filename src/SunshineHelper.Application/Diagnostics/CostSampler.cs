using System.Globalization;

namespace SunshineHelper.Application.Diagnostics;

/// <summary>One reading of this process: the CPU time used so far and the memory in use.</summary>
public readonly record struct ProcessReading(TimeSpan CpuTime, long WorkingSetBytes)
{
    /// <summary>The CPU time as the Windows timer charges it, when <see cref="CpuTime"/> comes from a finer
    /// source (the smoke test counts cycles). Only shown beside the result.</summary>
    public TimeSpan? TimerCpuTime { get; init; }
}

/// <summary>
/// Cost of the app during a session (ROADMAP PF2, ADR 0043): every <see cref="Interval"/> it logs the
/// CPU share and the memory of the app, one line each, so <see cref="SessionReport"/> can sum them.
/// Two cheap reads and one log line per interval; nothing runs outside a session.
/// </summary>
public sealed class CostSampler : IDisposable
{
    public const string Area = "perf";

    public const string LinePrefix = "cost sample:";

    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    private readonly Func<ProcessReading> _read;
    private readonly IDiagnosticLog _log;
    private readonly TimeProvider _time;
    private readonly int _cores;
    private readonly Lock _gate = new();
    private CancellationTokenSource? _running;
    private ProcessReading _previous;
    private long _previousAt;

    public CostSampler(Func<ProcessReading> read, IDiagnosticLog log, TimeProvider time, int cores)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(time);
        _read = read;
        _log = log;
        _time = time;
        _cores = Math.Max(1, cores);
    }

    /// <summary>CPU use as a share of the whole machine, like the Task Manager shows it.</summary>
    public static double CpuPercent(TimeSpan cpuUsed, TimeSpan elapsed, int cores) =>
        elapsed <= TimeSpan.Zero ? 0 : cpuUsed.TotalSeconds / (elapsed.TotalSeconds * Math.Max(1, cores)) * 100;

    public static string Describe(double cpuPercent, double memoryMb) =>
        string.Create(CultureInfo.InvariantCulture, $"{LinePrefix} cpu={cpuPercent:F2}; mem-mb={memoryMb:F1}");

    /// <summary>Starts sampling (a session began). Does nothing when it already runs.</summary>
    public void Start()
    {
        lock (_gate)
        {
            if (_running is not null)
            {
                return;
            }

            _running = new CancellationTokenSource();
            Reset();
            RunAsync(_running.Token).Observe(_log, "cost", "cost sampling");
        }
    }

    /// <summary>Stops sampling (the session ended).</summary>
    public void Stop()
    {
        lock (_gate)
        {
            _running?.Cancel();
            _running?.Dispose();
            _running = null;
        }
    }

    public void Dispose() => Stop();

    /// <summary>Takes the reading the next sample is measured from.</summary>
    public void Reset()
    {
        _previous = _read();
        _previousAt = _time.GetTimestamp();
    }

    /// <summary>Reads again and logs the line for the time since the last reading.</summary>
    public void Sample()
    {
        ProcessReading now = _read();
        long at = _time.GetTimestamp();
        double cpu = CpuPercent(now.CpuTime - _previous.CpuTime, _time.GetElapsedTime(_previousAt, at), _cores);
        _previous = now;
        _previousAt = at;
        _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CostSample, Describe(cpu, now.WorkingSetBytes / 1048576.0));
    }

    private async Task RunAsync(CancellationToken token)
    {
        try
        {
            using var timer = new PeriodicTimer(Interval, _time);
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                Sample();
            }
        }
        catch (OperationCanceledException)
        {
            // The session ended.
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // The process cannot be read: measuring must never disturb the stream.
            _log.Write(DiagnosticLevel.Warning, Area, "cost sampling stopped: " + ex.Message);
        }
    }
}

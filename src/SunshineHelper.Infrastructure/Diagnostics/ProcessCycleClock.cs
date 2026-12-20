using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.Infrastructure.Diagnostics;

/// <summary>
/// Reads this process by CPU cycles, for the idle smoke test (ADR 0043). Windows charges process time in
/// steps of 15.6 ms, so an app that barely works passes or fails by luck (D-CI-CONSUMO-LIMITE); cycles
/// count what really ran. The cycles become time through a rate measured once, on a busy thread.
/// </summary>
public sealed partial class ProcessCycleClock
{
    private const int CalibrationRounds = 5;

    private static readonly TimeSpan _calibrationRound = TimeSpan.FromMilliseconds(50);

    private readonly double _cyclesPerSecond;

    private ProcessCycleClock(double cyclesPerSecond) => _cyclesPerSecond = cyclesPerSecond;

    /// <summary>Takes about a quarter of a second of one core: call it before the measured time.</summary>
    public static ProcessCycleClock Calibrate()
    {
        double best = 0;
        for (int round = 0; round < CalibrationRounds; round++)
        {
            ulong start = ThreadCycles();
            var watch = Stopwatch.StartNew();
            while (watch.Elapsed < _calibrationRound)
            {
                // Busy on purpose.
            }

            // The fastest round is the one the thread was least taken away from the core.
            best = Math.Max(best, (ThreadCycles() - start) / watch.Elapsed.TotalSeconds);
        }

        return best > 0 ? new ProcessCycleClock(best) : throw new InvalidOperationException("The CPU cycle counter did not move.");
    }

    public ProcessReading Read()
    {
        using var process = Process.GetCurrentProcess();
        if (!QueryProcessCycleTime(process.Handle, out ulong cycles))
        {
            throw new Win32Exception();
        }

        return new ProcessReading(TimeSpan.FromSeconds(cycles / _cyclesPerSecond), process.WorkingSet64)
        {
            TimerCpuTime = process.TotalProcessorTime,
        };
    }

    private static ulong ThreadCycles() =>
        QueryThreadCycleTime(GetCurrentThread(), out ulong cycles) ? cycles : throw new Win32Exception();

    [LibraryImport("kernel32.dll")]
    private static partial nint GetCurrentThread();

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool QueryThreadCycleTime(nint thread, out ulong cycles);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool QueryProcessCycleTime(nint process, out ulong cycles);
}

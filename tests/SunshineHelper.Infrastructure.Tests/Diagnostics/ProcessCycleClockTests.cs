using System.Diagnostics;
using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Infrastructure.Diagnostics;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Diagnostics;

public class ProcessCycleClockTests
{
    [Fact]
    public void Read_conta_o_trabalho_feito_entre_duas_leituras()
    {
        ProcessCycleClock clock = ProcessCycleClock.Calibrate();
        ProcessReading before = clock.Read();

        var watch = Stopwatch.StartNew();
        while (watch.ElapsedMilliseconds < 300)
        {
            // Busy on purpose: this is the work to be counted.
        }

        ProcessReading after = clock.Read();

        // Only a floor: other tests run in this process, and a loaded machine may take the thread away.
        (after.CpuTime - before.CpuTime).ShouldBeGreaterThan(TimeSpan.FromMilliseconds(50));
        after.TimerCpuTime.ShouldNotBeNull();
        after.WorkingSetBytes.ShouldBeGreaterThan(0);
    }
}

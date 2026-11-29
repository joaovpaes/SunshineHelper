using System.Diagnostics;
using Shouldly;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using SunshineHelper.Infrastructure.Pause;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Pause;

/// <summary>Runs against a throwaway <c>ping</c> started by the test itself; nothing else on the
/// machine is frozen. Every test resumes and ends what it started.</summary>
public sealed class WindowsProcessPauserTests : IDisposable
{
    // A process id Windows never hands out in practice (ids are small multiples of 4).
    private const int MissingProcessId = 0x7FFF_FFFC;

    private readonly WindowsProcessPauser _pauser = new();
    private readonly List<Process> _started = [];

    [Fact]
    public void Congela_e_solta_o_processo()
    {
        var ping = StartPing();
        var identity = IdentityOf(ping);

        _pauser.Freeze(identity).ShouldBe(ProcessPauseResult.Done);
        Eventually(() => AllThreadsSuspended(ping)).ShouldBeTrue();

        _pauser.Unfreeze(identity).ShouldBe(ProcessPauseResult.Done);
        Eventually(() => !AnyThreadSuspended(ping)).ShouldBeTrue();
        ping.HasExited.ShouldBeFalse();
    }

    [Fact]
    public void Outro_horario_de_inicio_e_outro_processo()
    {
        var ping = StartPing();
        var other = IdentityOf(ping) with { StartedAt = IdentityOf(ping).StartedAt.AddHours(-1) };

        _pauser.Freeze(other).ShouldBe(ProcessPauseResult.Gone);

        AnyThreadSuspended(ping).ShouldBeFalse();
    }

    [Fact]
    public void Processo_que_nao_existe_sumiu()
    {
        var missing = new ProcessIdentity(MissingProcessId, "nada", DateTimeOffset.Now);

        _pauser.Freeze(missing).ShouldBe(ProcessPauseResult.Gone);
        _pauser.Unfreeze(missing).ShouldBe(ProcessPauseResult.Gone);
    }

    [Fact]
    public void Processo_que_ja_terminou_sumiu()
    {
        var ping = StartPing(count: 1);
        var identity = IdentityOf(ping);
        ping.WaitForExit(10_000).ShouldBeTrue();

        _pauser.Unfreeze(identity).ShouldBe(ProcessPauseResult.Gone);
    }

    public void Dispose()
    {
        foreach (var process in _started)
        {
            try
            {
                if (!process.HasExited)
                {
                    _ = _pauser.Unfreeze(IdentityOf(process));
                    process.Kill();
                    process.WaitForExit(5_000);
                }
            }
            catch (InvalidOperationException)
            {
                // Already gone.
            }

            process.Dispose();
        }
    }

    private static ProcessIdentity IdentityOf(Process process) =>
        new(process.Id, process.ProcessName, new DateTimeOffset(process.StartTime));

    /// <summary>Windows takes a moment to show the new thread states after a freeze or an unfreeze,
    /// so the tests wait up to three seconds for them instead of reading once.</summary>
    private static bool Eventually(Func<bool> condition)
    {
        var watch = Stopwatch.StartNew();
        while (!condition())
        {
            if (watch.ElapsedMilliseconds > 3_000)
            {
                return false;
            }

            System.Threading.Thread.Sleep(50);
        }

        return true;
    }

    private static bool AllThreadsSuspended(Process process)
    {
        process.Refresh();
        foreach (ProcessThread thread in process.Threads)
        {
            if (thread.ThreadState != System.Diagnostics.ThreadState.Wait || thread.WaitReason != ThreadWaitReason.Suspended)
            {
                return false;
            }
        }

        return process.Threads.Count > 0;
    }

    private static bool AnyThreadSuspended(Process process)
    {
        process.Refresh();
        foreach (ProcessThread thread in process.Threads)
        {
            if (thread.ThreadState == System.Diagnostics.ThreadState.Wait && thread.WaitReason == ThreadWaitReason.Suspended)
            {
                return true;
            }
        }

        return false;
    }

    private Process StartPing(int count = 60)
    {
        var info = new ProcessStartInfo("ping", "-n " + count.ToString(System.Globalization.CultureInfo.InvariantCulture) + " 127.0.0.1")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
        };
        var process = Process.Start(info) ?? throw new InvalidOperationException("ping did not start");
        _started.Add(process);
        return process;
    }
}

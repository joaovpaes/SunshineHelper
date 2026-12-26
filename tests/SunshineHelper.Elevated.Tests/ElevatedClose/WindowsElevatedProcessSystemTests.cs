using System.Diagnostics;
using System.Globalization;
using System.Security.Principal;
using Shouldly;
using SunshineHelper.Elevated.ElevatedClose;
using Xunit;

namespace SunshineHelper.Elevated.Tests.ElevatedClose;

/// <summary>Runs against a throwaway <c>ping</c> started by the test itself; nothing else on the
/// machine is touched. Whether a process counts as elevated depends on how the runner is set up, so
/// that answer is read but not asserted.</summary>
public sealed class WindowsElevatedProcessSystemTests : IDisposable
{
    // A process id Windows never hands out in practice (ids are small multiples of 4).
    private const int MissingProcessId = 0x7FFF_FFFC;

    private readonly WindowsElevatedProcessSystem _system = new();
    private readonly List<Process> _started = [];

    [Fact]
    public void Open_le_nome_pai_e_inicio_do_processo()
    {
        var ping = StartPing();

        _system.Open(ping.Id, ElevatedCloseOperation.Close, out ITargetProcess? opened).ShouldBe(OpenStatus.Opened);
        opened.ShouldNotBeNull();
        using ITargetProcess target = opened;

        target.Node.ProcessId.ShouldBe(ping.Id);
        target.Node.Name.ShouldBe("ping", StringCompareShould.IgnoreCase);
        target.Node.ParentProcessId.ShouldBe(Environment.ProcessId);
        target.Node.StartTime.ShouldBe(StartTimeOf(ping));
        target.BelongsToCaller.ShouldBeTrue();
        target.IsCritical.ShouldBeFalse();
        _ = target.IsElevated;
    }

    [Fact]
    public void Processo_sem_janela_nao_tem_janela_nem_aceita_pedido_de_fechar()
    {
        var ping = StartPing();

        _system.Open(ping.Id, ElevatedCloseOperation.Close, out ITargetProcess? opened).ShouldBe(OpenStatus.Opened);
        opened.ShouldNotBeNull();
        using ITargetProcess target = opened;

        target.HasVisibleWindow.ShouldBeFalse();
        target.RequestClose().ShouldBeFalse();
        ping.HasExited.ShouldBeFalse();
    }

    [Fact]
    public void Processo_sem_janela_nao_tem_janela_sempre_por_cima_nem_vem_para_a_frente()
    {
        var ping = StartPing();

        _system.Open(ping.Id, ElevatedCloseOperation.Focus, out ITargetProcess? opened).ShouldBe(OpenStatus.Opened);
        opened.ShouldNotBeNull();
        using ITargetProcess target = opened;

        target.HasSingleTopmostWindow.ShouldBeFalse();
        target.BringTopmostWindowToFront().ShouldBeFalse();
        ping.HasExited.ShouldBeFalse();
    }

    [Fact]
    public void O_modo_inteiro_recusa_trazer_para_a_frente_um_processo_que_nao_e_o_app()
    {
        var ping = StartPing();
        string id = ping.Id.ToString(CultureInfo.InvariantCulture);
        string start = StartTimeOf(ping).ToString(CultureInfo.InvariantCulture);

        ElevatedCloseMode.Run(["elevated-close", "focus", id, start]).ShouldBe((int)ElevatedCloseExitCode.NotTheApp);
        ping.HasExited.ShouldBeFalse();
    }

    [Fact]
    public void Kill_encerra_o_processo()
    {
        var ping = StartPing();

        _system.Open(ping.Id, ElevatedCloseOperation.Kill, out ITargetProcess? opened).ShouldBe(OpenStatus.Opened);
        opened.ShouldNotBeNull();
        using ITargetProcess target = opened;

        target.Kill().ShouldBeTrue();
        ping.WaitForExit(5_000).ShouldBeTrue();
    }

    [Fact]
    public void Kill_sem_o_direito_de_encerrar_nao_encerra()
    {
        var ping = StartPing();

        _system.Open(ping.Id, ElevatedCloseOperation.Close, out ITargetProcess? opened).ShouldBe(OpenStatus.Opened);
        opened.ShouldNotBeNull();
        using ITargetProcess target = opened;

        target.Kill().ShouldBeFalse();
        ping.HasExited.ShouldBeFalse();
    }

    [Fact]
    public void Open_de_processo_que_nao_existe()
    {
        _system.Open(MissingProcessId, ElevatedCloseOperation.Close, out ITargetProcess? opened).ShouldBe(OpenStatus.NotFound);

        opened.ShouldBeNull();
    }

    [Fact]
    public void Describe_le_o_proprio_processo()
    {
        using var self = Process.GetCurrentProcess();

        ProcessNode? node = _system.Describe(Environment.ProcessId);

        node.ShouldNotBeNull();
        node.ProcessId.ShouldBe(Environment.ProcessId);
        node.Name.ShouldBe(self.ProcessName, StringCompareShould.IgnoreCase);
        node.StartTime.ShouldBe(StartTimeOf(self));
    }

    [Fact]
    public void Describe_de_processo_que_nao_existe_devolve_nulo()
    {
        _system.Describe(MissingProcessId).ShouldBeNull();
    }

    [Fact]
    public void Quem_ja_saiu_ainda_diz_quem_o_abriu_enquanto_alguem_o_segura()
    {
        Process ping = StartPing();
        int id = ping.Id;
        long start = StartTimeOf(ping);
        _system.Describe(id).ShouldNotBeNull().Ended.ShouldBeFalse();
        ping.Kill();
        ping.WaitForExit(5_000).ShouldBeTrue();

        ProcessNode ended = _system.Describe(id).ShouldNotBeNull();

        ended.Ended.ShouldBeTrue();
        ended.ParentProcessId.ShouldBe(Environment.ProcessId);
        ended.StartTime.ShouldBe(start);
        ended.RunsAsSystemOrElevated.ShouldBeFalse();

        // Nobody holds it any more: Windows forgets it, and the id may go to another process.
        ping.Dispose();
        Eventually(() => _system.Describe(id) is not { } node || node.StartTime != start, 30_000).ShouldBeTrue();
    }

    // 259 is also what Windows answers for a program that still runs: in doubt, nothing is told about it.
    [Fact]
    public void Quem_saiu_com_o_codigo_de_quem_ainda_roda_nao_conta()
    {
        using Process program = Process.Start(new ProcessStartInfo("cmd.exe", "/c exit 259") { CreateNoWindow = true })!;
        program.WaitForExit(10_000).ShouldBeTrue();
        program.ExitCode.ShouldBe(259);

        _system.Describe(program.Id).ShouldBeNull();
    }

    [Fact]
    public void Quem_ja_saiu_nao_e_alvo()
    {
        Process ping = StartPing();
        string id = ping.Id.ToString(CultureInfo.InvariantCulture);
        string start = StartTimeOf(ping).ToString(CultureInfo.InvariantCulture);
        ping.Kill();
        ping.WaitForExit(5_000).ShouldBeTrue();

        ElevatedCloseMode.Run(["elevated-close", "kill", id, start])
            .ShouldBeOneOf((int)ElevatedCloseExitCode.NotInspectable, (int)ElevatedCloseExitCode.NotFound);
    }

    // The account Sunshine's service runs as. The runner is elevated; a developer PC usually is not.
    [Fact]
    public void Describe_le_um_processo_do_sistema()
    {
        using var identity = WindowsIdentity.GetCurrent();
        Assert.SkipUnless(new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator), "Needs an elevated test process (the CI runner).");
        using Process winlogon = Process.GetProcessesByName("winlogon")[0];

        ProcessNode node = _system.Describe(winlogon.Id).ShouldNotBeNull();

        node.Name.ShouldBe("winlogon", StringCompareShould.IgnoreCase);
        node.RunsAsSystemOrElevated.ShouldBeTrue();
        node.ParentProcessId.ShouldBeGreaterThan(0);
        node.Ended.ShouldBeFalse();
    }

    [Fact]
    public void O_modo_inteiro_recusa_um_processo_que_nao_veio_do_Sunshine()
    {
        var ping = StartPing();
        string id = ping.Id.ToString(CultureInfo.InvariantCulture);
        string start = StartTimeOf(ping).ToString(CultureInfo.InvariantCulture);

        int exitCode = ElevatedCloseMode.Run(["elevated-close", "kill", id, start]);

        // On a runner without elevation the answer is "not elevated"; with it, "not started by Sunshine".
        exitCode.ShouldBeOneOf((int)ElevatedCloseExitCode.NotElevated, (int)ElevatedCloseExitCode.NotStartedBySunshine);
        ping.HasExited.ShouldBeFalse();
    }

    [Fact]
    public void O_modo_inteiro_recusa_outro_horario_de_inicio()
    {
        var ping = StartPing();
        string id = ping.Id.ToString(CultureInfo.InvariantCulture);
        string start = (StartTimeOf(ping) + 1).ToString(CultureInfo.InvariantCulture);

        ElevatedCloseMode.Run(["elevated-close", "kill", id, start]).ShouldBe((int)ElevatedCloseExitCode.NotFound);
        ping.HasExited.ShouldBeFalse();
    }

    [Fact]
    public void Suspend_e_Resume_congelam_e_soltam_o_processo()
    {
        var ping = StartPing();

        _system.Open(ping.Id, ElevatedCloseOperation.Suspend, out ITargetProcess? opened).ShouldBe(OpenStatus.Opened);
        opened.ShouldNotBeNull();
        using ITargetProcess target = opened;

        target.Freeze().ShouldBeTrue();
        Eventually(() => ThreadsSuspended(ping)).ShouldBeTrue();

        target.Unfreeze().ShouldBeTrue();
        Eventually(() => !ThreadsSuspended(ping)).ShouldBeTrue();
        ping.HasExited.ShouldBeFalse();
    }

    public void Dispose()
    {
        foreach (var process in _started)
        {
            try
            {
                if (!process.HasExited)
                {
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

    /// <summary>Windows takes a moment to show the new thread states after a freeze or an unfreeze,
    /// so the tests wait up to three seconds for them instead of reading once.</summary>
    private static bool Eventually(Func<bool> condition, int limitMs = 3_000)
    {
        var watch = Stopwatch.StartNew();
        while (!condition())
        {
            if (watch.ElapsedMilliseconds > limitMs)
            {
                return false;
            }

            System.Threading.Thread.Sleep(50);
        }

        return true;
    }

    private static bool ThreadsSuspended(Process process)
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

    private static long StartTimeOf(Process process) => process.StartTime.ToUniversalTime().ToFileTimeUtc();

    private Process StartPing()
    {
        var info = new ProcessStartInfo("ping", "-n 60 127.0.0.1")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
        };
        var process = Process.Start(info) ?? throw new InvalidOperationException("ping did not start");
        _started.Add(process);
        return process;
    }
}

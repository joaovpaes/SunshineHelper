using System.Diagnostics;
using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Infrastructure.CloseGame;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.CloseGame;

/// <summary>What can run on the CI runner without the scheduled task: nothing here registers or
/// starts it. The wait reads the system's process list, the same read that identifies a game
/// running as administrator, so these tests also check that read against .NET's own values.</summary>
public sealed class WindowsElevatedGameCloserTests
{
    private readonly WindowsElevatedGameCloser _closer = new();

    [Fact]
    public async Task O_proprio_processo_e_achado_na_lista_do_sistema_com_o_mesmo_inicio()
    {
        ProcessIdentity self = Self();

        bool gone = await _closer.WaitForExitAsync(self, TimeSpan.Zero, TestContext.Current.CancellationToken);

        gone.ShouldBeFalse();
    }

    [Fact]
    public async Task Mesmo_PID_com_outro_inicio_conta_como_outro_processo()
    {
        ProcessIdentity self = Self();
        ProcessIdentity other = self with { StartedAt = self.StartedAt.AddTicks(1) };

        bool gone = await _closer.WaitForExitAsync(other, TimeSpan.Zero, TestContext.Current.CancellationToken);

        gone.ShouldBeTrue();
    }

    [Fact]
    public async Task Processo_que_terminou_conta_como_fechado()
    {
        using Process ping = Process.Start(new ProcessStartInfo("ping", "-n 2 127.0.0.1")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
        })!;
        var identity = new ProcessIdentity(ping.Id, ping.ProcessName, new DateTimeOffset(ping.StartTime));
        await ping.WaitForExitAsync(TestContext.Current.CancellationToken);

        bool gone = await _closer.WaitForExitAsync(identity, TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        gone.ShouldBeTrue();
    }

    [Fact]
    public async Task Sem_a_tarefa_registrada_a_permissao_nao_existe()
    {
        // With the task registered (a PC where the user allowed it) this would really start the
        // elevated helper against the test process, so it only runs where the task is absent.
        Assert.SkipWhen(ElevatedCloseTaskReader.Read().Registered, "The elevated task is registered on this PC; the CI runner never has it.");
        ProcessIdentity self = Self();

        ElevatedCloseAttempt attempt = await _closer.RunAsync(ElevatedCloseOperation.Close, self, TestContext.Current.CancellationToken);

        // The runner never has the task (no test installs it), so nothing is started.
        attempt.Status.ShouldBe(ElevatedCloseStatus.NotAllowed);
    }

    [Fact]
    public async Task Congelar_e_trazer_a_frente_sem_a_tarefa_registrada_nao_inicia_nada()
    {
        Assert.SkipWhen(ElevatedCloseTaskReader.Read().Registered, "The elevated task is registered on this PC; the CI runner never has it.");
        ProcessIdentity self = Self();

        ElevatedCloseAttempt attempt = await _closer.SuspendAndFocusAsync(self, self with { Id = self.Id + 1 }, TestContext.Current.CancellationToken);

        attempt.Status.ShouldBe(ElevatedCloseStatus.NotAllowed);
    }

    [Fact]
    public async Task Congelar_e_trazer_a_frente_nao_aceita_processo_ausente()
    {
        ProcessIdentity self = Self();

        await Should.ThrowAsync<ArgumentNullException>(() => _closer.SuspendAndFocusAsync(null!, self, TestContext.Current.CancellationToken));
        await Should.ThrowAsync<ArgumentNullException>(() => _closer.SuspendAndFocusAsync(self, null!, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task O_pedido_com_dois_processos_nao_passa_pelo_RunAsync()
    {
        await Should.ThrowAsync<ArgumentOutOfRangeException>(() => _closer.RunAsync(ElevatedCloseOperation.SuspendAndFocus, Self(), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_espera_pelo_fim_usa_o_relogio_injetado_e_nao_o_do_sistema()
    {
        // The test process never exits; the stepping clock jumps over each wait, so a 30 s timeout
        // ends at once instead of after 30 real seconds.
        var clock = new SteppingTimeProvider();
        var closer = new WindowsElevatedGameCloser(clock);

        bool gone = await closer.WaitForExitAsync(Self(), TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

        gone.ShouldBeFalse();
        clock.Waited.ShouldBeGreaterThanOrEqualTo(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void O_aquecimento_so_le_a_tarefa_e_vale_com_ou_sem_ela()
    {
        // Read only: it never starts the task, so it runs on any PC (D-OVERLAY-PRIMEIRA-ABERTURA).
        Should.NotThrow(WindowsElevatedGameCloser.WarmUp);
    }

    private static ProcessIdentity Self()
    {
        using Process self = Process.GetCurrentProcess();
        return new ProcessIdentity(self.Id, self.ProcessName, new DateTimeOffset(self.StartTime));
    }
}

/// <summary>A clock whose timers fire at once and move the time forward by the wait.</summary>
internal sealed class SteppingTimeProvider : TimeProvider
{
    private DateTimeOffset _now = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    public TimeSpan Waited { get; private set; }

    public override DateTimeOffset GetUtcNow() => _now;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        _now += dueTime;
        Waited += dueTime;
        callback(state);
        return new NoTimer();
    }

    private sealed class NoTimer : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period) => true;

        public void Dispose()
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

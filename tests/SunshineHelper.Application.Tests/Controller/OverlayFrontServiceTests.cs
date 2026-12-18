using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Tests.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.Controller;

/// <summary>The front through the administrator task (ADR 0017, section 7): only over a program that
/// runs as administrator, always for the app's own process, and each outcome in the log.</summary>
public sealed class OverlayFrontServiceTests
{
    private static readonly DateTimeOffset _started = new(2026, 11, 30, 1, 0, 0, TimeSpan.Zero);
    private static readonly ProcessIdentity _app = new(4242, "SunshineHelper", _started);
    private static readonly ProcessIdentity _game = new(300, "bravo", _started.AddMinutes(5));

    private readonly FakeFocusTask _task = new();
    private readonly ListDiagnosticLog _log = new();
    private ProcessIdentity? _self = _app;

    [Fact]
    public async Task Pede_a_frente_para_o_proprio_app_quando_o_jogo_roda_como_administrador()
    {
        OverlayFrontResult result = await Service().BringForwardAsync(Elevated(), "when it opened", TestContext.Current.CancellationToken);

        result.ShouldBe(OverlayFrontResult.InFront);
        var call = _task.Calls.ShouldHaveSingleItem();
        call.Operation.ShouldBe(ElevatedCloseOperation.Focus);
        call.Process.ShouldBe(_app);
        _log.Contains(DiagnosticLevel.Info, "took the front over 'bravo' through the administrator task (when it opened)").ShouldBeTrue();
    }

    [Fact]
    public async Task Com_um_programa_comum_na_frente_nao_chama_a_tarefa()
    {
        var front = new ForegroundWindow(ForegroundStatus.Found, _game, 3000);

        OverlayFrontResult result = await Service().BringForwardAsync(front, "when it opened", TestContext.Current.CancellationToken);

        result.ShouldBe(OverlayFrontResult.NotNeeded);
        _task.Calls.ShouldBeEmpty();
        _log.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void Jogo_identificado_que_recusa_a_mensagem_do_app_conta_como_administrador()
    {
        // D-OVERLAY-ABRIR-ADMIN: the app can read the start time of a game run as administrator,
        // so the window in front comes as Found; Windows refusing the app's message tells it apart.
        var front = new ForegroundWindow(ForegroundStatus.Found, _game, 3000);
        var service = new OverlayFrontService(_task, () => _app, _log, (_, _) => WindowCloseResult.Denied);

        ForegroundWindow seen = service.Classify(front);

        seen.ShouldBe(front with { Status = ForegroundStatus.Elevated });
        OverlayFrontService.NeedsTask(seen).ShouldBeTrue();
    }

    [Theory]
    [InlineData(WindowCloseResult.Sent)]
    [InlineData(WindowCloseResult.Gone)]
    public void Jogo_que_aceita_a_mensagem_continua_comum(WindowCloseResult probe)
    {
        var front = new ForegroundWindow(ForegroundStatus.Found, _game, 3000);
        var service = new OverlayFrontService(_task, () => _app, _log, (_, _) => probe);

        service.Classify(front).ShouldBe(front);
    }

    [Fact]
    public void Sem_janela_ou_sem_conferencia_nada_muda()
    {
        int probes = 0;
        var service = new OverlayFrontService(_task, () => _app, _log, (_, _) =>
        {
            probes++;
            return WindowCloseResult.Denied;
        });

        service.Classify(ForegroundWindow.Nothing).ShouldBe(ForegroundWindow.Nothing);
        service.Classify(new ForegroundWindow(ForegroundStatus.Found, _game)).Status.ShouldBe(ForegroundStatus.Found);
        Service().Classify(new ForegroundWindow(ForegroundStatus.Found, _game, 3000)).Status.ShouldBe(ForegroundStatus.Found);
        probes.ShouldBe(0);
    }

    [Fact]
    public async Task Sem_a_permissao_explica_onde_ligar()
    {
        _task.Answer = new ElevatedCloseAttempt(ElevatedCloseStatus.NotAllowed);

        OverlayFrontResult result = await Service().BringForwardAsync(Elevated(), "when it opened", TestContext.Current.CancellationToken);

        result.ShouldBe(OverlayFrontResult.NotAllowed);
        _log.Contains(DiagnosticLevel.Info, "'Allow closing administrator games'").ShouldBeTrue();
    }

    [Fact]
    public async Task Auxiliar_antigo_pede_para_atualizar()
    {
        _task.Answer = new ElevatedCloseAttempt(ElevatedCloseStatus.Finished, (int)ElevatedCloseReason.BadArguments);

        OverlayFrontResult result = await Service().BringForwardAsync(Elevated(), "when it opened", TestContext.Current.CancellationToken);

        result.ShouldBe(OverlayFrontResult.Outdated);
        _log.Contains(DiagnosticLevel.Warning, "click 'Update' on the General screen").ShouldBeTrue();
    }

    [Fact]
    public async Task Recusa_da_tarefa_vai_para_o_log_com_o_motivo()
    {
        _task.Answer = new ElevatedCloseAttempt(ElevatedCloseStatus.Finished, (int)ElevatedCloseReason.NoVisibleWindow);

        OverlayFrontResult result = await Service().BringForwardAsync(Elevated(), "after the change", TestContext.Current.CancellationToken);

        result.ShouldBe(OverlayFrontResult.Refused);
        _log.Contains(DiagnosticLevel.Warning, "did not bring the overlay over 'bravo' (after the change): the process has no visible window").ShouldBeTrue();
    }

    [Fact]
    public async Task Windows_mantendo_a_outra_janela_na_frente_e_recusa()
    {
        _task.Answer = new ElevatedCloseAttempt(ElevatedCloseStatus.Finished, (int)ElevatedCloseReason.ActionFailed);

        OverlayFrontResult result = await Service().BringForwardAsync(Elevated(), "when it opened", TestContext.Current.CancellationToken);

        result.ShouldBe(OverlayFrontResult.Refused);
        _log.Contains(DiagnosticLevel.Warning, "Windows refused the action").ShouldBeTrue();
    }

    [Fact]
    public async Task Sem_resposta_a_tempo()
    {
        _task.Answer = new ElevatedCloseAttempt(ElevatedCloseStatus.Unknown);

        OverlayFrontResult result = await Service().BringForwardAsync(Elevated(), "when it opened", TestContext.Current.CancellationToken);

        result.ShouldBe(OverlayFrontResult.NoAnswer);
        _log.Contains(DiagnosticLevel.Info, "did not answer in time").ShouldBeTrue();
    }

    [Fact]
    public async Task Tarefa_que_nao_inicia_e_falha()
    {
        _task.Answer = new ElevatedCloseAttempt(ElevatedCloseStatus.Failed);

        OverlayFrontResult result = await Service().BringForwardAsync(Elevated(), "when it opened", TestContext.Current.CancellationToken);

        result.ShouldBe(OverlayFrontResult.Failed);
        _log.Contains(DiagnosticLevel.Warning, "could not be started").ShouldBeTrue();
    }

    [Fact]
    public async Task Sem_o_proprio_processo_nao_chama_a_tarefa()
    {
        _self = null;

        OverlayFrontResult result = await Service().BringForwardAsync(Elevated(), "when it opened", TestContext.Current.CancellationToken);

        result.ShouldBe(OverlayFrontResult.Failed);
        _task.Calls.ShouldBeEmpty();
        _log.Contains(DiagnosticLevel.Warning, "could not read this app's own process").ShouldBeTrue();
    }

    [Fact]
    public async Task Programa_de_administrador_sem_nome_conhecido()
    {
        var front = new ForegroundWindow(ForegroundStatus.Elevated);

        OverlayFrontResult result = await Service().BringForwardAsync(front, "when it opened", TestContext.Current.CancellationToken);

        result.ShouldBe(OverlayFrontResult.InFront);
        _log.Contains(DiagnosticLevel.Info, "over 'a program'").ShouldBeTrue();
    }

    [Fact]
    public void So_um_programa_de_administrador_precisa_da_tarefa()
    {
        OverlayFrontService.NeedsTask(Elevated()).ShouldBeTrue();
        OverlayFrontService.NeedsTask(new ForegroundWindow(ForegroundStatus.Found, _game, 3000)).ShouldBeFalse();
        OverlayFrontService.NeedsTask(new ForegroundWindow(ForegroundStatus.NotInspectable)).ShouldBeFalse();
        OverlayFrontService.NeedsTask(ForegroundWindow.Nothing).ShouldBeFalse();
        OverlayFrontService.NeedsTask(null).ShouldBeFalse();
    }

    [Fact]
    public void Argumentos_nulos_sao_recusados()
    {
        Should.Throw<ArgumentNullException>(() => new OverlayFrontService(null!, () => _app, _log));
        Should.Throw<ArgumentNullException>(() => new OverlayFrontService(_task, null!, _log));
        Should.Throw<ArgumentNullException>(() => new OverlayFrontService(_task, () => _app, null!));
    }

    private static ForegroundWindow Elevated() => new(ForegroundStatus.Elevated, _game, 3000);

    private OverlayFrontService Service() => new(_task, () => _self, _log);

    /// <summary>The scheduled task, answering whatever the test sets.</summary>
    private sealed class FakeFocusTask : IElevatedGameCloser
    {
        public Task<ElevatedCloseAttempt> SuspendAndFocusAsync(ProcessIdentity game, ProcessIdentity app, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public ElevatedCloseAttempt Answer { get; set; } = new(ElevatedCloseStatus.Finished, 0);

        public List<(ElevatedCloseOperation Operation, ProcessIdentity Process)> Calls { get; } = [];

        public Task<ElevatedCloseAttempt> RunAsync(ElevatedCloseOperation operation, ProcessIdentity process, CancellationToken cancellationToken)
        {
            Calls.Add((operation, process));
            return Task.FromResult(Answer);
        }

        public Task<bool> WaitForExitAsync(ProcessIdentity process, TimeSpan timeout, CancellationToken cancellationToken) =>
            throw new NotSupportedException("focus never waits for a process to exit");
    }
}

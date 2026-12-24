using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>A slow game that leaves on its own after the wait (D-FECHAR-DEMORA-AVISO).</summary>
public sealed class CloseGameLateExitTests : CloseGameServiceTest
{
    [Fact]
    public async Task Jogo_lento_que_fecha_depois_da_espera_conta_como_fechado_e_volta_ao_launcher()
    {
        // D-FECHAR-DEMORA-AVISO: PRAGMATA saiu uns 8 s depois do pedido, 3 s depois do "não fechou".
        (await HoldAsync()).Result.ShouldBe(CloseGameResult.AwaitingConfirmation);
        _env.Calls.ShouldNotContain("front:Playnite.FullscreenApp");
        _env.Running.Remove(_game);

        (await WatchAsync()).ShouldBe("Charlie");

        _env.Calls.ShouldContain("wait:200:15000");
        _env.Calls.ShouldContain("front:Playnite.FullscreenApp");
        _service.PendingConfirmation.ShouldBeNull();
        _log.Contains(DiagnosticLevel.Info, "closed on its own after the wait").ShouldBeTrue();
        (await HoldAsync()).Result.ShouldBe(CloseGameResult.CoolingDown);
    }

    [Fact]
    public async Task A_game_that_leaves_late_is_announced_as_closed()
    {
        // D-CORTINA-JANELA-NA-FRENTE: the curtain is still up and hears about the game only from here.
        List<string> events = [];
        _service.Closing += name => events.Add("closing:" + name);
        _service.Closed += result => events.Add("closed:" + result);
        await HoldAsync();
        _env.Running.Remove(_game);

        await WatchAsync();

        events.ShouldBe(["closing:Charlie", "closed:AwaitingConfirmation", "closed:Closed"]);
    }

    [Fact]
    public async Task A_espera_tardia_usa_so_o_que_resta_da_confirmacao()
    {
        await HoldAsync();
        Advance(TimeSpan.FromSeconds(4));

        (await WatchAsync()).ShouldBeNull();

        _env.Calls.ShouldContain("wait:200:11000");
        _service.PendingConfirmation.ShouldBe(_game);
        _env.Calls.ShouldNotContain("front:Playnite.FullscreenApp");
    }

    [Fact]
    public async Task Sem_jogo_pendente_a_espera_tardia_nao_olha_nada()
    {
        _env.ClosesPolitely.Add(_game.Id);
        await HoldAsync();
        _env.Calls.Clear();

        (await WatchAsync()).ShouldBeNull();

        _env.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Segunda_segurada_durante_a_espera_tardia_fica_com_o_resultado()
    {
        List<CloseGameResult> announced = [];
        _service.Closed += announced.Add;
        await HoldAsync();
        _env.WaitGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<string?> watch = WatchAsync();

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.Forced);
        _env.WaitGate.SetResult();

        (await watch).ShouldBeNull();
        _env.Calls.Count(call => call == "front:Playnite.FullscreenApp").ShouldBe(1);
        announced.ShouldBe([CloseGameResult.AwaitingConfirmation, CloseGameResult.Forced]);
    }

    [Fact]
    public async Task Transmissao_que_termina_durante_a_espera_tardia_nao_traz_o_launcher()
    {
        await HoldAsync();
        _env.WaitGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<string?> watch = WatchAsync();

        _service.Reset();
        _env.Running.Remove(_game);
        _env.WaitGate.SetResult();

        (await watch).ShouldBeNull();
        _env.Calls.ShouldNotContain("front:Playnite.FullscreenApp");
    }

    [Fact]
    public async Task Jogo_de_administrador_lento_e_olhado_pela_tarefa()
    {
        _env.DeniesClose.Add(_game.Id);
        _env.AllowTask();
        (await HoldAsync()).Result.ShouldBe(CloseGameResult.AwaitingConfirmation);
        _env.Running.Remove(_game);

        (await WatchAsync()).ShouldBe("Charlie");

        _env.Calls.ShouldContain("waitElevated:200:15000");
    }
}

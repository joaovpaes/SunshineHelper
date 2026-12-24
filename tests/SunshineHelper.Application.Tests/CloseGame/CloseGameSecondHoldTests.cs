using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>A game that does not close: the second hold that ends it, and what takes the wait away.</summary>
public sealed class CloseGameSecondHoldTests : CloseGameServiceTest
{
    [Fact]
    public async Task Jogo_do_launcher_que_ignora_o_pedido_e_encerrado_na_segunda_segurada()
    {
        var emulator = _env.StartWindowedChild(_playnite, 300, "Ryujinx", _sessionStart.AddMinutes(5));
        _env.Focus(_playnite);

        var first = await HoldAsync();
        first.Result.ShouldBe(CloseGameResult.AwaitingConfirmation);
        first.ProcessName.ShouldBe("Ryujinx");

        Advance(TimeSpan.FromSeconds(3));
        var second = await HoldAsync();

        second.Result.ShouldBe(CloseGameResult.Forced);
        _env.Calls.ShouldContain("killTree:300");
        _env.Calls.ShouldNotContain("killTree:100");
        _env.Running.ShouldContain(_playnite);
        _env.Running.ShouldNotContain(emulator);
    }

    [Fact]
    public async Task Jogo_sem_menu_sair_pede_segunda_segurada_e_encerra_o_mesmo_processo()
    {
        var first = await HoldAsync();
        first.Result.ShouldBe(CloseGameResult.AwaitingConfirmation);
        _service.PendingConfirmation.ShouldBe(_game);
        _env.Calls.ShouldNotContain(c => c.StartsWith("kill", StringComparison.Ordinal));

        // O foco mudou para o Playnite: a segunda segurada continua mirando o jogo.
        _env.Focus(_playnite);
        Advance(TimeSpan.FromSeconds(8));
        var second = await HoldAsync();

        second.Result.ShouldBe(CloseGameResult.Forced);
        second.ProcessName.ShouldBe("Charlie");
        _env.Calls.ShouldContain("killTree:200");
        _env.Running.ShouldNotContain(_game);
        _env.Running.ShouldContain(_playnite);
        _service.PendingConfirmation.ShouldBeNull();
    }

    [Fact]
    public async Task Confirmacao_expira_e_a_segurada_seguinte_comeca_do_zero()
    {
        (await HoldAsync()).Result.ShouldBe(CloseGameResult.AwaitingConfirmation);
        _env.Focus(_playnite);

        Advance(TimeSpan.FromSeconds(16));
        _service.PendingConfirmation.ShouldBeNull();
        var later = await HoldAsync();

        later.Result.ShouldBe(CloseGameResult.Protected);
        _env.Running.ShouldContain(_game);
        _env.Calls.ShouldNotContain(c => c.StartsWith("kill", StringComparison.Ordinal));
        _log.Contains(DiagnosticLevel.Info, "expired").ShouldBeTrue();
    }

    [Fact]
    public async Task Encerrar_sem_confirmar_encerra_na_primeira_segurada()
    {
        _settings.Current = Settings(force: true);

        var outcome = await HoldAsync();

        outcome.Result.ShouldBe(CloseGameResult.Forced);
        _env.Calls.ShouldContain("killTree:200");
    }

    [Fact]
    public async Task Jogo_que_nao_morre_vira_aviso_e_pausa()
    {
        _env.Unkillable.Add(_game.Id);
        await HoldAsync();

        var outcome = await HoldAsync();

        outcome.Result.ShouldBe(CloseGameResult.ForceFailed);
        _log.Contains(DiagnosticLevel.Warning, "could not end 'Charlie'").ShouldBeTrue();
        (await HoldAsync()).Result.ShouldBe(CloseGameResult.CoolingDown);
    }

    [Fact]
    public async Task Filho_protegido_faz_encerrar_so_o_jogo()
    {
        _env.Children[_game.Id] = [new ProcessIdentity(500, "explorer", _sessionStart.AddMinutes(2))];
        _settings.Current = Settings(force: true);

        var outcome = await HoldAsync();

        outcome.Result.ShouldBe(CloseGameResult.Forced);
        _env.Calls.ShouldContain("killOne:200");
        _env.Calls.ShouldNotContain("killTree:200");
    }

    [Fact]
    public async Task Reset_esquece_a_confirmacao_e_a_pausa()
    {
        (await HoldAsync()).Result.ShouldBe(CloseGameResult.AwaitingConfirmation);

        _service.Reset();

        _service.PendingConfirmation.ShouldBeNull();
        _env.Focus(_playnite);
        (await HoldAsync()).Result.ShouldBe(CloseGameResult.Protected);
        _env.Running.ShouldContain(_game);
    }

    [Fact]
    public async Task Transmissao_que_termina_durante_a_espera_nao_deixa_confirmacao_pendente()
    {
        _env.WaitGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<CloseGameOutcome> hold = HoldAsync();

        _service.Reset();
        _env.WaitGate.SetResult();
        var outcome = await hold;

        outcome.Result.ShouldBe(CloseGameResult.NoSession);
        _service.PendingConfirmation.ShouldBeNull();
        _log.Contains(DiagnosticLevel.Info, "the stream ended meanwhile").ShouldBeTrue();
    }
}

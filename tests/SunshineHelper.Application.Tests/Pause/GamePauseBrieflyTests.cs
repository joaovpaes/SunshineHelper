using Shouldly;
using SunshineHelper.Application.Pause;
using Xunit;

namespace SunshineHelper.Application.Tests.Pause;

/// <summary>CE5 (docs/adr/0070-modo-desktop-para-corrigir-erros.md): a frozen window does not obey, so the paused game runs for an
/// instant while it is minimized, and is paused again.</summary>
public class GamePauseBrieflyTests : GamePauseServiceTest
{
    [Fact]
    public async Task O_jogo_pausado_roda_durante_o_trabalho_e_volta_a_ficar_pausado_com_o_mesmo_registro()
    {
        await PauseAsync();
        string? record = _paused.Content;
        _pauser.Calls.Clear();
        _time.Now += TimeSpan.FromMinutes(3);

        (await _service.RunBrieflyAsync(Work, Token)).ShouldBeTrue();

        _pauser.Calls.ShouldBe(["resume:200", "work", "suspend:200"]);
        _service.IsPausedGame(_game).ShouldBeTrue();
        _paused.Content.ShouldBe(record, "the 10 minutes go on from the first pause");
    }

    [Fact]
    public async Task Sem_jogo_pausado_so_faz_o_trabalho()
    {
        (await _service.RunBrieflyAsync(Work, Token)).ShouldBeTrue();

        _pauser.Calls.ShouldBe(["work"]);
    }

    // The app cannot minimize it: letting it run would only cost the pause.
    [Fact]
    public async Task Jogo_de_administrador_pausado_continua_pausado_e_nada_e_feito()
    {
        _env.FocusElevated(_game);
        _env.AllowTask();
        await PauseAsync();
        _env.Calls.Clear();
        _pauser.Calls.Clear();

        (await _service.RunBrieflyAsync(Work, Token)).ShouldBeFalse();

        _pauser.Calls.ShouldBeEmpty();
        _env.Calls.ShouldBeEmpty();
        _service.IsPaused.ShouldBeTrue();
    }

    [Theory]
    [InlineData(ProcessPauseResult.Gone)]
    [InlineData(ProcessPauseResult.Failed)]
    public async Task Jogo_que_nao_pausa_de_novo_roda_e_o_app_nao_diz_que_esta_pausado(ProcessPauseResult second)
    {
        await PauseAsync();
        _pauser.SuspendAnswer = second;

        (await _service.RunBrieflyAsync(Work, Token)).ShouldBeTrue();

        _service.IsPaused.ShouldBeFalse();
        _paused.Content.ShouldBeNull();
    }

    [Fact]
    public async Task Erro_no_trabalho_ainda_deixa_o_jogo_pausado()
    {
        await PauseAsync();
        _pauser.Calls.Clear();

        await Should.ThrowAsync<InvalidOperationException>(() => _service.RunBrieflyAsync(_ => throw new InvalidOperationException(), Token));

        _pauser.Calls.ShouldBe(["resume:200", "suspend:200"]);
        _service.IsPaused.ShouldBeTrue();
    }

    private Task Work(CancellationToken cancellationToken)
    {
        _pauser.Calls.Add("work");
        return Task.CompletedTask;
    }
}

using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>The "close window" shortcut of the overlay over a game that runs as administrator.</summary>
public sealed class CloseGameShortcutTests : CloseGameServiceTest
{
    [Fact]
    public async Task Atalho_com_jogo_comum_na_frente_nao_faz_nada_e_deixa_as_teclas_irem()
    {
        _env.AllowTask();

        bool handled = await _service.CloseElevatedWindowAsync(_env.Foreground, TestContext.Current.CancellationToken);

        handled.ShouldBeFalse();
        _env.Calls.ShouldNotContain(c => c.StartsWith("task", StringComparison.Ordinal));
        _env.Calls.ShouldNotContain(c => c.StartsWith("closeWindow", StringComparison.Ordinal));
        _env.Running.ShouldContain(_game);
    }

    [Fact]
    public async Task Atalho_com_jogo_de_administrador_visto_pelo_teste_da_janela_fecha_pela_tarefa()
    {
        _env.AllowTask();
        _env.DeniesClose.Add(_game.Id);
        _env.ClosesPolitely.Add(_game.Id);

        bool handled = await _service.CloseElevatedWindowAsync(_env.Foreground, TestContext.Current.CancellationToken);

        handled.ShouldBeTrue();
        _env.Calls.ShouldContain("probe:200:2000");
        _env.Calls.ShouldContain("task:close:200");
        _env.Calls.ShouldNotContain(c => c.StartsWith("closeWindow", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Atalho_com_jogo_de_administrador_identificado_fecha_pela_tarefa_sem_testar_a_janela()
    {
        _env.AllowTask();
        _env.ClosesPolitely.Add(_game.Id);
        _env.FocusElevated(_game);

        (await _service.CloseElevatedWindowAsync(_env.Foreground, TestContext.Current.CancellationToken)).ShouldBeTrue();

        _env.Calls.ShouldNotContain(c => c.StartsWith("probe", StringComparison.Ordinal));
        _env.Calls.ShouldContain("task:close:200");
    }

    [Fact]
    public async Task Atalho_com_jogo_de_administrador_e_fechar_jogo_desligado_nao_fecha_e_avisa()
    {
        _settings.Current = Settings(enabled: false);
        _env.AllowTask();
        _env.FocusElevated(_game);

        (await _service.CloseElevatedWindowAsync(_env.Foreground, TestContext.Current.CancellationToken)).ShouldBeTrue();

        _env.Calls.ShouldNotContain(c => c.StartsWith("task", StringComparison.Ordinal));
        _log.Contains(DiagnosticLevel.Warning, "cannot reach it").ShouldBeTrue();
    }

    [Fact]
    public async Task Atalho_com_jogo_de_administrador_sem_a_permissao_avisa_e_nao_fecha()
    {
        _env.FocusElevated(_game);

        (await _service.CloseElevatedWindowAsync(_env.Foreground, TestContext.Current.CancellationToken)).ShouldBeTrue();

        _env.Running.ShouldContain(_game);
        _log.Contains(DiagnosticLevel.Warning, "Allow closing administrator games").ShouldBeTrue();
    }

    [Fact]
    public async Task Atalho_com_programa_de_administrador_protegido_nao_fecha()
    {
        _settings.Current = Settings(protectedNames: _gameProtected);
        _env.AllowTask();
        _env.FocusElevated(_game);

        (await _service.CloseElevatedWindowAsync(_env.Foreground, TestContext.Current.CancellationToken)).ShouldBeTrue();

        _env.Calls.ShouldNotContain(c => c.StartsWith("task", StringComparison.Ordinal));
        _env.Running.ShouldContain(_game);
    }

    [Fact]
    public async Task Atalho_sem_transmissao_nao_fecha_jogo_de_administrador()
    {
        _store.Content = null;
        _env.AllowTask();
        _env.FocusElevated(_game);

        (await _service.CloseElevatedWindowAsync(_env.Foreground, TestContext.Current.CancellationToken)).ShouldBeTrue();

        _env.Calls.ShouldNotContain(c => c.StartsWith("task", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Atalho_sem_janela_na_frente_deixa_as_teclas_irem()
    {
        (await _service.CloseElevatedWindowAsync(ForegroundWindow.Nothing, TestContext.Current.CancellationToken)).ShouldBeFalse();
        (await _service.CloseElevatedWindowAsync(new ForegroundWindow(ForegroundStatus.NotInspectable), TestContext.Current.CancellationToken)).ShouldBeFalse();
    }
}

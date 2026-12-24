using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>Back to the launcher after a game closed: focus, size and place of its window.</summary>
public sealed class CloseGameReturnTests : CloseGameServiceTest
{
    private static readonly string[] _noNames = [];

    [Fact]
    public async Task Voltar_ao_launcher_desligado_nao_mexe_no_foco()
    {
        _settings.Current = Settings(returnToLauncher: false);
        _env.ClosesPolitely.Add(_game.Id);

        await HoldAsync();

        _env.Calls.ShouldNotContain(c => c.StartsWith("front", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Sem_launcher_configurado_nao_tenta_voltar()
    {
        _settings.Current = Settings(launcher: _noNames);
        _env.ClosesPolitely.Add(_game.Id);

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.Closed);

        _env.Calls.ShouldNotContain(c => c.StartsWith("front", StringComparison.Ordinal));
        _env.Calls.ShouldNotContain(c => c.StartsWith("fit", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Windows_recusar_trazer_o_launcher_so_fica_no_log()
    {
        _env.BringToFrontWorks = false;
        _env.ClosesPolitely.Add(_game.Id);

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.Closed);

        _log.Contains(DiagnosticLevel.Info, "could not bring").ShouldBeTrue();
    }

    [Fact]
    public async Task Launcher_deslocado_e_encaixado_no_monitor_depois_de_vir_para_a_frente()
    {
        _env.Fit = LauncherFit.Fitted;
        _env.ClosesPolitely.Add(_game.Id);

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.Closed);

        int front = _env.Calls.IndexOf("front:Playnite.FullscreenApp");
        int fit = _env.Calls.IndexOf("fit:Playnite.FullscreenApp");
        front.ShouldBeGreaterThanOrEqualTo(0);
        fit.ShouldBeGreaterThan(front);
        _log.Contains(DiagnosticLevel.Info, "fitted 'Playnite.FullscreenApp' to its monitor").ShouldBeTrue();
    }

    [Fact]
    public async Task Launcher_que_nao_pode_ser_encaixado_vira_aviso_no_log()
    {
        _env.Fit = LauncherFit.Failed;
        _env.ClosesPolitely.Add(_game.Id);

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.Closed);

        _log.Contains(DiagnosticLevel.Warning, "could not be fitted").ShouldBeTrue();
    }

    [Theory]
    [InlineData(LauncherFit.AlreadyCovers)]
    [InlineData(LauncherFit.NotFullScreen)]
    [InlineData(LauncherFit.NoWindow)]
    public async Task Launcher_que_nao_precisa_de_ajuste_nao_escreve_nada(LauncherFit fit)
    {
        _env.Fit = fit;
        _env.ClosesPolitely.Add(_game.Id);

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.Closed);

        _log.Contains(DiagnosticLevel.Info, "fitted").ShouldBeFalse();
        _log.Contains(DiagnosticLevel.Warning, "could not be fitted").ShouldBeFalse();
    }

    [Fact]
    public async Task Ao_voltar_ao_launcher_o_tamanho_da_janela_vai_para_o_log()
    {
        _env.ClosesPolitely.Add(_game.Id);

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.Closed);

        _log.Contains(DiagnosticLevel.Info, "launcher layout").ShouldBeTrue();
    }

    [Fact]
    public async Task Sem_tamanho_da_janela_nada_e_escrito_no_log()
    {
        _env.WindowLayout = null;
        _env.ClosesPolitely.Add(_game.Id);

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.Closed);

        _log.Contains(DiagnosticLevel.Info, "launcher layout").ShouldBeFalse();
    }
}

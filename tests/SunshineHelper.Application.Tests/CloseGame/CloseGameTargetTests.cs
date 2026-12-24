using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>Which program the combo may close: the game in front, the one game the launcher started, and never a protected
/// one.</summary>
public sealed class CloseGameTargetTests : CloseGameServiceTest
{
    private static readonly string[] _helperProtected = ["PlayniteHelper"];

    [Fact]
    public async Task Desligado_nao_olha_nada()
    {
        _settings.Current = Settings(enabled: false);

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.Disabled);

        _env.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Sem_transmissao_nao_fecha()
    {
        _store.Content = null;

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.NoSession);

        _env.Calls.ShouldNotContain("foreground");
    }

    [Fact]
    public async Task Sessao_que_falhou_ao_restaurar_nao_conta_como_transmissao()
    {
        _store.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _sessionStart, []).WithState(SessionState.RevertFailed));

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.NoSession);
    }

    [Fact]
    public async Task Sem_janela_em_foco_nao_faz_nada()
    {
        _env.Foreground = ForegroundWindow.Nothing;

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.NoTarget);
    }

    [Fact]
    public async Task Janela_que_nao_pode_ser_identificada_nao_fecha_nada()
    {
        _env.Foreground = new ForegroundWindow(ForegroundStatus.NotInspectable);

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.NotInspectable);

        _log.Contains(DiagnosticLevel.Warning, "could not be identified").ShouldBeTrue();
        _env.Calls.ShouldNotContain(c => c.StartsWith("task", StringComparison.Ordinal));
    }

    [Fact]
    public async Task O_launcher_em_foco_nunca_e_fechado()
    {
        _env.Focus(_playnite);

        var outcome = await HoldAsync();

        outcome.Result.ShouldBe(CloseGameResult.Protected);
        outcome.Protection.ShouldBe(CloseGameProtectionReason.Launcher);
        _env.Calls.ShouldNotContain(c => c.StartsWith("closeWindow", StringComparison.Ordinal));
        _env.Running.ShouldContain(_playnite);
    }

    [Fact]
    public async Task Launcher_em_foco_fecha_o_jogo_que_ele_abriu()
    {
        // Playnite em tela cheia fica com o foco enquanto o emulador mostra o jogo.
        var emulator = _env.StartWindowedChild(_playnite, 300, "Ryujinx", _sessionStart.AddMinutes(5));
        _env.ClosesPolitely.Add(emulator.Id);
        _env.Focus(_playnite);

        var outcome = await HoldAsync();

        outcome.Result.ShouldBe(CloseGameResult.Closed);
        outcome.ProcessName.ShouldBe("Ryujinx");
        _env.Calls.ShouldContain("closeWindow:300:3000");
        _env.Running.ShouldContain(_playnite);
        _env.Running.ShouldNotContain(emulator);
        _log.Contains(DiagnosticLevel.Info, "closing the game it started, 'Ryujinx'").ShouldBeTrue();
    }

    [Fact]
    public async Task Launcher_em_foco_com_dois_programas_com_janela_nao_adivinha()
    {
        _env.StartWindowedChild(_playnite, 300, "Ryujinx", _sessionStart.AddMinutes(5));
        _env.StartWindowedChild(_playnite, 400, "OutroJogo", _sessionStart.AddMinutes(6));
        _env.Focus(_playnite);

        var outcome = await HoldAsync();

        outcome.Result.ShouldBe(CloseGameResult.AmbiguousTarget);
        _env.Calls.ShouldNotContain(c => c.StartsWith("closeWindow", StringComparison.Ordinal));
        _log.Contains(DiagnosticLevel.Info, "Ryujinx, OutroJogo").ShouldBeTrue();
    }

    [Fact]
    public async Task Filho_do_launcher_aberto_antes_da_transmissao_nao_e_alvo()
    {
        _env.StartWindowedChild(_playnite, 300, "Ryujinx", _sessionStart.AddMinutes(-10));
        _env.Focus(_playnite);

        var outcome = await HoldAsync();

        outcome.Result.ShouldBe(CloseGameResult.Protected);
        outcome.Protection.ShouldBe(CloseGameProtectionReason.Launcher);
        _env.Calls.ShouldNotContain(c => c.StartsWith("closeWindow", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Filho_protegido_do_launcher_e_ignorado_e_o_jogo_e_o_alvo()
    {
        _settings.Current = Settings(protectedNames: _helperProtected);
        _env.StartWindowedChild(_playnite, 300, "PlayniteHelper", _sessionStart.AddMinutes(1));
        var game = _env.StartWindowedChild(_playnite, 400, "Ryujinx", _sessionStart.AddMinutes(5));
        _env.ClosesPolitely.Add(game.Id);
        _env.Focus(_playnite);

        var outcome = await HoldAsync();

        outcome.Result.ShouldBe(CloseGameResult.Closed);
        outcome.ProcessName.ShouldBe("Ryujinx");
        _env.Calls.ShouldNotContain("closeWindow:300:3000");
    }

    [Fact]
    public async Task Jogo_do_launcher_que_nao_pode_ser_identificado_nao_fecha_nada()
    {
        _env.HiddenChildren[_playnite.Id] = 1;
        _env.Focus(_playnite);

        var outcome = await HoldAsync();

        outcome.Result.ShouldBe(CloseGameResult.NotInspectable);
        _log.Contains(DiagnosticLevel.Warning, "could not be identified").ShouldBeTrue();
        _env.Calls.ShouldNotContain(c => c.StartsWith("closeWindow", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("explorer")]
    [InlineData("sunshine")]
    [InlineData("SunshineHelper")]
    [InlineData("ApplicationFrameHost")]
    public async Task Programas_do_windows_do_sunshine_e_do_app_sao_protegidos(string name)
    {
        _env.Focus(_env.Start(300, name, _sessionStart.AddMinutes(5)));

        var outcome = await HoldAsync();

        outcome.Result.ShouldBe(CloseGameResult.Protected);
        outcome.Protection.ShouldBe(CloseGameProtectionReason.Fixed);
    }

    [Fact]
    public async Task Lista_de_protegidos_do_usuario_e_respeitada()
    {
        _settings.Current = Settings(protectedNames: _gameProtected);

        var outcome = await HoldAsync();

        outcome.Result.ShouldBe(CloseGameResult.Protected);
        outcome.Protection.ShouldBe(CloseGameProtectionReason.UserList);
    }

    [Fact]
    public async Task Programa_aberto_antes_da_transmissao_e_protegido()
    {
        _env.Focus(_env.Start(400, "Discord", _sessionStart.AddHours(-2)));

        var outcome = await HoldAsync();

        outcome.Result.ShouldBe(CloseGameResult.Protected);
        outcome.Protection.ShouldBe(CloseGameProtectionReason.StartedBeforeSession);
    }
}

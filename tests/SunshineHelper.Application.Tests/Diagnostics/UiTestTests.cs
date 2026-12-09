using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.Application.Tests.Diagnostics;

public class UiTestTests
{
    [Theory]
    [InlineData(new string[0], null)]
    [InlineData(new[] { "--minimized" }, null)]
    [InlineData(new[] { "--ui-test" }, null)]
    [InlineData(new[] { "--ui-test", "--minimized" }, null)]
    [InlineData(new[] { "--ui-test", "C:/x/FakeGame.exe" }, "C:/x/FakeGame.exe")]
    [InlineData(new[] { "--minimized", "--UI-TEST", "game.exe" }, "game.exe")]
    public void Request_le_o_caminho_do_jogo_falso(string[] args, string? expected) =>
        UiTestRequest.Parse(args).ShouldBe(expected);

    [Theory]
    [InlineData(new string[0], UiTestStop.None)]
    [InlineData(new[] { "--ui-test", "game.exe" }, UiTestStop.None)]
    [InlineData(new[] { "--ui-test-stop" }, UiTestStop.None)]
    [InlineData(new[] { "--ui-test-stop", "depois" }, UiTestStop.None)]
    [InlineData(new[] { "--ui-test", "game.exe", "--ui-test-stop", "hold" }, UiTestStop.Hold)]
    [InlineData(new[] { "--UI-TEST-STOP", "Fatal" }, UiTestStop.Fatal)]
    [InlineData(new[] { "--ui-test", "game.exe", "--ui-test-stop", "exit" }, UiTestStop.Exit)]
    public void Parada_desconhecida_roda_o_cenario_inteiro(string[] args, UiTestStop expected) =>
        UiTestRequest.ParseStop(args).ShouldBe(expected);

    [Fact]
    public void Flag_sem_caminho_ainda_conta_como_pedida() =>
        UiTestRequest.IsRequested(["--ui-test"]).ShouldBeTrue();

    [Fact]
    public void Relatorio_sem_passo_nao_passa() => new UiTestReport().Passed.ShouldBeFalse();

    [Fact]
    public void Relatorio_passa_so_se_todos_os_passos_passam()
    {
        var report = new UiTestReport();
        report.Add("a", true);
        report.Passed.ShouldBeTrue();

        report.Add("b", false, "faltou");
        report.Passed.ShouldBeFalse();
    }

    [Fact]
    public void Relatorio_vira_json_com_aspas_escapadas()
    {
        var report = new UiTestReport();
        report.Add("passo", false, "disse \"oi\" em C:/x");

        report.ToJson().ShouldBe("{\"passed\":false,\"steps\":[{\"name\":\"passo\",\"passed\":false,\"detail\":\"disse \\\"oi\\\" em C:/x\"}]}");
    }

    [Fact]
    public void Controle_falso_segura_os_botoes_ate_soltar()
    {
        var pad = new ScriptedGamepadReader();
        pad.Read(0).ShouldBe(new GamepadSample(true, GamepadButtons.None));

        pad.Hold(GamepadButtons.B | GamepadButtons.A);
        pad.Read(0).ShouldBe(new GamepadSample(true, GamepadButtons.B | GamepadButtons.A));

        pad.Release();
        pad.Read(0).Buttons.ShouldBe(GamepadButtons.None);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void Controle_falso_so_tem_a_posicao_zero(int index) =>
        pad().Read(index).ShouldBe(new GamepadSample(false, GamepadButtons.None));

    private static ScriptedGamepadReader pad() => new();
}

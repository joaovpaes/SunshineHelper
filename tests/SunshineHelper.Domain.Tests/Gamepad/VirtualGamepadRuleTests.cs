using Shouldly;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.Domain.Tests.Gamepad;

public class VirtualGamepadRuleTests
{
    private const string Good = "gamepad_driver = vigembus\ngamepad = x360\n";

    [Fact]
    public void ViGEmBus_instalado_e_as_duas_opcoes_certas_esta_ok()
    {
        var verdict = VirtualGamepadRule.Evaluate(Good, driverInstalled: true);

        verdict.Problems.ShouldBe(VirtualGamepadProblems.None);
        verdict.IsOk.ShouldBeTrue();
    }

    [Fact]
    public void ViGEmBus_ausente_e_problema()
    {
        var verdict = VirtualGamepadRule.Evaluate(Good, driverInstalled: false);

        verdict.Problems.ShouldBe(VirtualGamepadProblems.DriverMissing);
    }

    [Fact]
    public void Opcoes_ausentes_sao_o_padrao_do_Sunshine_e_nao_servem()
    {
        var verdict = VirtualGamepadRule.Evaluate("min_log_level = info\n", driverInstalled: true);

        verdict.Problems.ShouldBe(VirtualGamepadProblems.DriverOptionNotViGEm | VirtualGamepadProblems.GamepadNotX360);
        verdict.DriverOption.ShouldBeNull();
        verdict.GamepadOption.ShouldBeNull();
    }

    [Theory]
    [InlineData("gamepad_driver = all\ngamepad = x360", VirtualGamepadProblems.DriverOptionNotViGEm)]
    [InlineData("gamepad_driver = vigembus\ngamepad = auto", VirtualGamepadProblems.GamepadNotX360)]
    [InlineData("gamepad_driver = vigembus\ngamepad = ds4", VirtualGamepadProblems.GamepadNotX360)]
    public void Opcao_com_outro_valor_e_problema(string conf, VirtualGamepadProblems expected)
    {
        VirtualGamepadRule.Evaluate(conf, driverInstalled: true).Problems.ShouldBe(expected);
    }

    [Fact]
    public void Maiusculas_espacos_e_fim_de_linha_do_Windows_nao_atrapalham()
    {
        var verdict = VirtualGamepadRule.Evaluate("  GamePad_Driver=ViGEmBus\r\nGAMEPAD =  X360 \r\n", driverInstalled: true);

        verdict.IsOk.ShouldBeTrue();
    }

    [Fact]
    public void Linha_comentada_nao_conta()
    {
        var verdict = VirtualGamepadRule.Evaluate("# gamepad_driver = vigembus\ngamepad = x360", driverInstalled: true);

        verdict.Problems.ShouldBe(VirtualGamepadProblems.DriverOptionNotViGEm);
    }

    [Fact]
    public void Sem_ler_nada_nao_acusa_problema_e_fica_desconhecido()
    {
        var verdict = VirtualGamepadRule.Evaluate(sunshineConf: null, driverInstalled: null);

        verdict.Problems.ShouldBe(VirtualGamepadProblems.None);
        verdict.IsKnown.ShouldBeFalse();
        verdict.IsOk.ShouldBeFalse();
    }

    [Fact]
    public void Configuracao_ilegivel_ainda_confere_o_driver()
    {
        var verdict = VirtualGamepadRule.Evaluate(sunshineConf: null, driverInstalled: false);

        verdict.Problems.ShouldBe(VirtualGamepadProblems.DriverMissing);
        verdict.IsKnown.ShouldBeTrue();
    }

    [Fact]
    public void Descricao_para_o_log_traz_os_valores_lidos()
    {
        var verdict = VirtualGamepadRule.Evaluate("gamepad = auto", driverInstalled: false);

        verdict.Describe().ShouldBe("ViGEmBus not installed · gamepad_driver (default) · gamepad auto · problems: DriverMissing, DriverOptionNotViGEm, GamepadNotX360");
    }

    [Fact]
    public void Descricao_quando_esta_tudo_certo()
    {
        VirtualGamepadRule.Evaluate(Good, driverInstalled: true).Describe()
            .ShouldBe("ViGEmBus installed · gamepad_driver vigembus · gamepad x360 · ok");
    }
}

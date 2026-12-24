using Shouldly;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Domain.Tests.Transitions;

/// <summary>The rule with a store in the way: minimize it, ask about it, pull back to show it, and come back.</summary>
public sealed class CurtainRuleLauncherTests : CurtainRuleTest
{
    [Fact]
    public void Uma_pergunta_durante_o_aviso_da_loja_tira_o_aviso_e_a_cortina()
    {
        var asking = LauncherFor(_timings.LauncherAttention);

        var step = CurtainRule.Tick(asking, CurtainFront.Question, _t0.AddSeconds(10), _timings);

        step.Actions.ShouldBe(CurtainActions.HideAttention | CurtainActions.Hide);
        step.State.ShouldBe(CurtainState.Hidden);
    }

    [Fact]
    public void Uma_pergunta_com_a_cortina_recolhida_encerra_a_transicao_sem_voltar()
    {
        var step = CurtainRule.Tick(Retracted(), CurtainFront.Question, _t0.AddMinutes(2), _timings);

        step.Actions.ShouldBe(CurtainActions.None);
        step.State.ShouldBe(CurtainState.Hidden);
    }

    [Fact]
    public void Launcher_a_frente_e_minimizado()
    {
        var state = Open(CurtainKind.Launch);

        var step = CurtainRule.Tick(state, CurtainFront.KnownLauncher, _t0.AddSeconds(1), _timings);

        step.Actions.ShouldBe(CurtainActions.MinimizeFront);
        step.State.Phase.ShouldBe(CurtainPhase.Covering);
    }

    [Fact]
    public void Launcher_que_volta_a_frente_por_mais_que_o_tempo_de_atencao_pede_atencao()
    {
        var state = LauncherFor(_timings.LauncherAttention);

        state.Phase.ShouldBe(CurtainPhase.Attention);
    }

    [Fact]
    public void Launcher_sumido_por_um_tempo_recomeca_a_contagem()
    {
        var state = Open(CurtainKind.Launch);
        state = CurtainRule.Tick(state, CurtainFront.KnownLauncher, _t0.AddSeconds(1), _timings).State;
        state = CurtainRule.Tick(state, CurtainFront.Other, _t0.AddSeconds(4), _timings).State;

        var step = CurtainRule.Tick(state, CurtainFront.KnownLauncher, _t0.AddSeconds(10), _timings);

        step.Actions.ShouldBe(CurtainActions.MinimizeFront);
        step.State.Phase.ShouldBe(CurtainPhase.Covering);
    }

    [Fact]
    public void Atencao_mostra_o_aviso_e_para_de_minimizar()
    {
        var state = LauncherFor(_timings.LauncherAttention - TimeSpan.FromSeconds(1));
        state.Phase.ShouldBe(CurtainPhase.Covering);

        var step = CurtainRule.Tick(state, CurtainFront.KnownLauncher, _t0.AddSeconds(1) + _timings.LauncherAttention, _timings);
        step.Actions.ShouldBe(CurtainActions.ShowAttention);

        var next = CurtainRule.Tick(step.State, CurtainFront.KnownLauncher, _t0.AddSeconds(20), _timings);
        next.Actions.ShouldBe(CurtainActions.None);
    }

    [Fact]
    public void A_na_atencao_recolhe_a_cortina_e_mostra_o_launcher()
    {
        var state = LauncherFor(_timings.LauncherAttention);

        var step = CurtainRule.PressA(state, _t0.AddSeconds(10));

        step.Actions.ShouldBe(CurtainActions.HideAttention | CurtainActions.Retract);
        step.State.Phase.ShouldBe(CurtainPhase.Retracted);
    }

    [Fact]
    public void B_na_atencao_continua_esperando_e_nao_pergunta_de_novo()
    {
        var state = LauncherFor(_timings.LauncherAttention);

        var step = CurtainRule.PressB(state);
        step.Actions.ShouldBe(CurtainActions.HideAttention);
        step.State.Phase.ShouldBe(CurtainPhase.Covering);

        var later = CurtainRule.Tick(step.State, CurtainFront.KnownLauncher, _t0.AddSeconds(40), _timings);
        later.Actions.ShouldBe(CurtainActions.MinimizeFront);
        later.State.Phase.ShouldBe(CurtainPhase.Covering);
    }

    [Fact]
    public void Loja_que_espera_o_Jogar_pergunta_na_hora_ao_abrir_um_jogo()
    {
        var step = CurtainRule.Tick(Open(CurtainKind.Launch), CurtainFront.WaitingLauncher, _t0.AddSeconds(1), _timings);

        step.Actions.ShouldBe(CurtainActions.ShowAttention);
        step.State.Phase.ShouldBe(CurtainPhase.Attention);

        var next = CurtainRule.Tick(step.State, CurtainFront.WaitingLauncher, _t0.AddSeconds(2), _timings);
        next.Actions.ShouldBe(CurtainActions.None);
    }

    [Fact]
    public void Loja_que_espera_o_Jogar_fica_a_mostra_depois_do_A()
    {
        var asked = CurtainRule.Tick(Open(CurtainKind.Launch), CurtainFront.WaitingLauncher, _t0.AddSeconds(1), _timings).State;
        var shown = CurtainRule.PressA(asked, _t0.AddSeconds(2)).State;

        var step = CurtainRule.Tick(shown, CurtainFront.WaitingLauncher, _t0.AddSeconds(30), _timings);

        step.Actions.ShouldBe(CurtainActions.None);
        step.State.Phase.ShouldBe(CurtainPhase.Retracted);
    }

    [Fact]
    public void Loja_que_espera_o_Jogar_e_minimizada_depois_do_B_e_nao_pergunta_de_novo()
    {
        var asked = CurtainRule.Tick(Open(CurtainKind.Launch), CurtainFront.WaitingLauncher, _t0.AddSeconds(1), _timings).State;

        var step = CurtainRule.Tick(CurtainRule.PressB(asked).State, CurtainFront.WaitingLauncher, _t0.AddSeconds(3), _timings);

        step.Actions.ShouldBe(CurtainActions.MinimizeFront);
        step.State.Phase.ShouldBe(CurtainPhase.Covering);
    }

    [Theory]
    [InlineData(CurtainKind.Connect)]
    [InlineData(CurtainKind.Close)]
    public void Loja_que_espera_o_Jogar_e_minimizada_como_as_outras_fora_da_abertura(CurtainKind kind)
    {
        var step = CurtainRule.Tick(Open(kind), CurtainFront.WaitingLauncher, _t0.AddSeconds(1), _timings);

        step.Actions.ShouldBe(CurtainActions.MinimizeFront);
    }

    [Fact]
    public void Launcher_que_sai_da_frente_sozinho_tira_o_aviso()
    {
        var state = LauncherFor(_timings.LauncherAttention);

        var step = CurtainRule.Tick(state, CurtainFront.Other, _t0.AddSeconds(20), _timings);

        step.Actions.ShouldBe(CurtainActions.HideAttention);
        step.State.Phase.ShouldBe(CurtainPhase.Covering);
    }

    [Fact]
    public void Novo_aviso_durante_a_atencao_tira_o_aviso_e_troca_o_conteudo()
    {
        var state = LauncherFor(_timings.LauncherAttention);

        var step = CurtainRule.Open(state, CurtainKind.GameEnded, _t0.AddSeconds(20), _timings);

        step.Actions.ShouldBe(CurtainActions.UpdateContent | CurtainActions.HideAttention);
        step.State.Phase.ShouldBe(CurtainPhase.Covering);
    }

    [Fact]
    public void Novo_aviso_com_a_cortina_recolhida_mostra_de_novo()
    {
        var step = CurtainRule.Open(Retracted(), CurtainKind.GameEnded, _t0.AddSeconds(30), _timings);

        step.Actions.ShouldBe(CurtainActions.UpdateContent | CurtainActions.Show);
        step.State.Phase.ShouldBe(CurtainPhase.Covering);
    }

    [Fact]
    public void Cancelado_durante_a_atencao_tira_o_aviso()
    {
        var step = CurtainRule.Cancelled(LauncherFor(_timings.LauncherAttention), _t0.AddSeconds(20), _timings);

        step.Actions.ShouldBe(CurtainActions.FocusPlaynite | CurtainActions.UpdateContent | CurtainActions.HideAttention);
        step.State.Kind.ShouldBe(CurtainKind.BackToPlaynite);
    }

    [Fact]
    public void Cancelado_com_a_cortina_recolhida_mostra_de_novo()
    {
        var step = CurtainRule.Cancelled(Retracted(), _t0.AddSeconds(30), _timings);

        step.Actions.ShouldBe(CurtainActions.FocusPlaynite | CurtainActions.UpdateContent | CurtainActions.Show);
        step.State.Phase.ShouldBe(CurtainPhase.Covering);
    }

    [Fact]
    public void Limite_estourado_durante_a_atencao_tira_o_aviso_e_volta_ao_Playnite()
    {
        var state = LauncherFor(_timings.LauncherAttention);

        var step = CurtainRule.Tick(state, CurtainFront.KnownLauncher, state.Deadline, _timings);

        step.Actions.ShouldBe(CurtainActions.HideAttention | CurtainActions.FocusPlaynite | CurtainActions.NoticeTimeout | CurtainActions.UpdateContent);
        step.State.Kind.ShouldBe(CurtainKind.BackToPlaynite);
    }

    [Fact]
    public void Fim_da_transmissao_com_a_cortina_recolhida_so_esquece_o_estado()
    {
        var step = CurtainRule.End(Retracted());

        step.Actions.ShouldBe(CurtainActions.None);
        step.State.ShouldBe(CurtainState.Hidden);
    }

    [Fact]
    public void A_e_B_fora_da_atencao_nao_fazem_nada()
    {
        var state = Open(CurtainKind.Launch);

        CurtainRule.PressA(state, _t0).Actions.ShouldBe(CurtainActions.None);
        CurtainRule.PressB(state).Actions.ShouldBe(CurtainActions.None);
    }

    [Fact]
    public void Recolhida_nao_minimiza_o_launcher_nem_estoura_o_limite()
    {
        var state = Retracted();

        var step = CurtainRule.Tick(state, CurtainFront.KnownLauncher, _t0.AddMinutes(10), _timings);

        step.Actions.ShouldBe(CurtainActions.None);
        step.State.Phase.ShouldBe(CurtainPhase.Retracted);
    }

    [Fact]
    public void Recolhida_volta_sozinha_quando_o_launcher_sai_da_frente()
    {
        var state = Retracted();
        var now = _t0.AddMinutes(2);

        var step = CurtainRule.Tick(state, CurtainFront.Other, now, _timings);

        step.Actions.ShouldBe(CurtainActions.Show);
        step.State.Phase.ShouldBe(CurtainPhase.Covering);
        step.State.Deadline.ShouldBe(now + _timings.Launch);
    }

    [Fact]
    public void Recolhida_tolera_o_launcher_trocando_de_janela()
    {
        var seen = _t0.AddMinutes(2);
        var state = CurtainRule.Tick(Retracted(), CurtainFront.KnownLauncher, seen, _timings).State;

        var gap = CurtainRule.Tick(state, CurtainFront.Other, seen + _timings.LauncherGone, _timings);
        gap.Actions.ShouldBe(CurtainActions.None);
        gap.State.Phase.ShouldBe(CurtainPhase.Retracted);

        var gone = CurtainRule.Tick(gap.State, CurtainFront.Other, seen + _timings.LauncherGone + TimeSpan.FromSeconds(0.25), _timings);
        gone.Actions.ShouldBe(CurtainActions.Show);
    }

    [Fact]
    public void Recolhida_termina_quando_o_jogo_assume_a_frente()
    {
        var state = Retracted();
        state = CurtainRule.Tick(state, CurtainFront.Target, _t0.AddMinutes(2), _timings).State;

        var step = CurtainRule.Tick(state, CurtainFront.Target, _t0.AddMinutes(2).AddSeconds(0.25), _timings);

        step.Actions.ShouldBe(CurtainActions.None);
        step.State.ShouldBe(CurtainState.Hidden);
    }

    [Fact]
    public void Destino_confirmado_durante_a_atencao_tira_o_aviso_e_a_cortina()
    {
        var state = LauncherFor(_timings.LauncherAttention);
        state = CurtainRule.Tick(state, CurtainFront.Target, _t0.AddSeconds(20), _timings).State;

        var step = CurtainRule.Tick(state, CurtainFront.Target, _t0.AddSeconds(20.25), _timings);

        step.Actions.ShouldBe(CurtainActions.HideAttention | CurtainActions.Hide);
        step.State.ShouldBe(CurtainState.Hidden);
    }

    [Fact]
    public void Fim_da_transmissao_tira_a_cortina_sem_aviso()
    {
        var state = LauncherFor(_timings.LauncherAttention);

        var step = CurtainRule.End(state);

        step.Actions.ShouldBe(CurtainActions.HideAttention | CurtainActions.Hide);
        step.State.ShouldBe(CurtainState.Hidden);
        CurtainRule.End(CurtainState.Hidden).Actions.ShouldBe(CurtainActions.None);
    }

    [Fact]
    public void Loja_escondida_e_20_segundos_sem_o_jogo_faz_a_pergunta()
    {
        var state = Hidden();

        CurtainRule.Tick(state, CurtainFront.Other, _t0.AddSeconds(19.75), _timings).Actions.ShouldBe(CurtainActions.None);
        var step = CurtainRule.Tick(state, CurtainFront.Other, _t0 + _timings.LauncherQuiet, _timings);

        step.Actions.ShouldBe(CurtainActions.ShowAttention);
        step.State.Phase.ShouldBe(CurtainPhase.Attention);
    }

    [Fact]
    public void A_pergunta_da_loja_escondida_fica_mesmo_sem_loja_a_frente()
    {
        var asked = Quiet();

        var step = CurtainRule.Tick(asked, CurtainFront.Other, _t0.AddSeconds(30), _timings);

        step.Actions.ShouldBe(CurtainActions.None);
        step.State.Phase.ShouldBe(CurtainPhase.Attention);
    }

    [Fact]
    public void A_na_pergunta_da_loja_escondida_traz_a_loja_e_espera_ela_aparecer()
    {
        var step = CurtainRule.PressA(Quiet(), _t0.AddSeconds(25));

        step.Actions.ShouldBe(CurtainActions.HideAttention | CurtainActions.Retract | CurtainActions.RestoreLauncher);
        var next = CurtainRule.Tick(step.State, CurtainFront.Other, _t0.AddSeconds(25.25), _timings);
        next.State.Phase.ShouldBe(CurtainPhase.Retracted);
    }

    [Fact]
    public void B_na_pergunta_da_loja_escondida_nao_pergunta_de_novo()
    {
        var waiting = CurtainRule.PressB(Quiet()).State;

        var step = CurtainRule.Tick(waiting, CurtainFront.Other, _t0.AddSeconds(30), _timings);

        step.Actions.ShouldBe(CurtainActions.None);
        step.State.Phase.ShouldBe(CurtainPhase.Covering);
    }

    [Theory]
    [InlineData(CurtainKind.Connect)]
    [InlineData(CurtainKind.Close)]
    public void Fora_do_inicio_de_jogo_a_loja_escondida_nao_pergunta(CurtainKind kind)
    {
        var state = CurtainRule.Tick(Open(kind), CurtainFront.KnownLauncher, _t0.AddSeconds(1), _timings).State;

        var step = CurtainRule.Tick(state, CurtainFront.Other, _t0.AddSeconds(14), _timings with { LauncherQuiet = TimeSpan.FromSeconds(5) });

        step.Actions.ShouldBe(CurtainActions.None);
    }

    [Fact]
    public void Loja_que_saiu_sozinha_depois_do_aviso_nao_volta_a_ser_perguntada()
    {
        var left = CurtainRule.Tick(LauncherFor(_timings.LauncherAttention), CurtainFront.Other, _t0.AddSeconds(19), _timings).State;

        var step = CurtainRule.Tick(left, CurtainFront.Other, _t0.AddSeconds(30), _timings);

        step.Actions.ShouldBe(CurtainActions.None);
    }

    private static CurtainState LauncherFor(TimeSpan duration)
    {
        var state = Open(CurtainKind.Launch);
        var start = _t0.AddSeconds(1);
        for (var at = start; at <= start + duration; at = at.AddSeconds(1))
        {
            state = CurtainRule.Tick(state, CurtainFront.KnownLauncher, at, _timings).State;
        }

        return state;
    }

    /// <summary>A game start where a store was minimized once and did not come back.</summary>
    private static CurtainState Hidden() =>
        CurtainRule.Tick(Open(CurtainKind.Launch), CurtainFront.KnownLauncher, _t0.AddSeconds(1), _timings).State;

    private static CurtainState Quiet() =>
        CurtainRule.Tick(Hidden(), CurtainFront.Other, _t0 + _timings.LauncherQuiet, _timings).State;

    private static CurtainState Retracted() => CurtainRule.PressA(LauncherFor(_timings.LauncherAttention), _t0.AddSeconds(10)).State;
}

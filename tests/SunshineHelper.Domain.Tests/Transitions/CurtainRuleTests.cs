using Shouldly;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Domain.Tests.Transitions;

public class CurtainRuleTests
{
    private static readonly DateTimeOffset _t0 = new(2026, 12, 11, 20, 0, 0, TimeSpan.Zero);
    private static readonly CurtainTimings _timings = CurtainTimings.Default;

    [Fact]
    public void Open_mostra_a_cortina_e_marca_o_limite_do_tipo()
    {
        var step = CurtainRule.Open(CurtainState.Hidden, CurtainKind.Launch, _t0, _timings);

        step.Actions.ShouldBe(CurtainActions.Show);
        step.State.Phase.ShouldBe(CurtainPhase.Covering);
        step.State.Kind.ShouldBe(CurtainKind.Launch);
        step.State.Deadline.ShouldBe(_t0 + _timings.Launch);
    }

    [Theory]
    [InlineData(CurtainKind.Connect)]
    [InlineData(CurtainKind.Close)]
    [InlineData(CurtainKind.GameEnded)]
    public void Destino_de_conectar_e_fechar_e_o_Playnite(CurtainKind kind)
    {
        CurtainRule.TargetOf(kind).ShouldBe(CurtainTarget.Playnite);
    }

    [Fact]
    public void Destino_de_iniciar_e_o_jogo()
    {
        CurtainRule.TargetOf(CurtainKind.Launch).ShouldBe(CurtainTarget.Game);
    }

    [Fact]
    public void Open_com_a_cortina_ja_visivel_so_troca_o_conteudo()
    {
        var covering = Open(CurtainKind.Launch);

        var step = CurtainRule.Open(covering, CurtainKind.GameEnded, _t0.AddSeconds(3), _timings);

        step.Actions.ShouldBe(CurtainActions.UpdateContent);
        step.State.Kind.ShouldBe(CurtainKind.GameEnded);
        step.State.Deadline.ShouldBe(_t0.AddSeconds(3) + _timings.GameEnded);
    }

    [Fact]
    public void Jogo_parou_durante_o_fechamento_pedido_nao_muda_nada()
    {
        var closing = Open(CurtainKind.Close);

        var step = CurtainRule.Open(closing, CurtainKind.GameEnded, _t0.AddSeconds(2), _timings);

        step.Actions.ShouldBe(CurtainActions.None);
        step.State.ShouldBe(closing);
    }

    [Fact]
    public void Jogo_que_sumiu_da_a_um_limite_maior_que_o_do_fechamento()
    {
        // The process can live ~30 s after its window is gone (D-JOGO-PRESO-APOS-SAIR).
        _timings.GameEnded.ShouldBeGreaterThan(TimeSpan.FromSeconds(30));
        _timings.LimitOf(CurtainKind.GameEnded).ShouldBe(_timings.GameEnded);
    }

    [Fact]
    public void Aviso_de_jogo_parou_depois_da_janela_sumir_nao_muda_nada()
    {
        var ended = Open(CurtainKind.GameEnded);

        var step = CurtainRule.Open(ended, CurtainKind.GameEnded, _t0.AddSeconds(10), _timings);

        step.Actions.ShouldBe(CurtainActions.None);
        step.State.ShouldBe(ended);
    }

    [Fact]
    public void Sai_so_depois_de_ler_o_destino_a_frente_duas_vezes_seguidas()
    {
        var state = Open(CurtainKind.Launch);

        var first = CurtainRule.Tick(state, CurtainFront.Target, _t0.AddSeconds(5), _timings);
        first.Actions.ShouldBe(CurtainActions.None);
        first.State.Phase.ShouldBe(CurtainPhase.Covering);

        var second = CurtainRule.Tick(first.State, CurtainFront.Target, _t0.AddSeconds(5.25), _timings);
        second.Actions.ShouldBe(CurtainActions.Hide);
        second.State.ShouldBe(CurtainState.Hidden);
    }

    [Fact]
    public void Outra_janela_entre_as_leituras_zera_a_confirmacao()
    {
        var state = Open(CurtainKind.Connect);
        state = CurtainRule.Tick(state, CurtainFront.Target, _t0.AddSeconds(1), _timings).State;
        state = CurtainRule.Tick(state, CurtainFront.Other, _t0.AddSeconds(1.25), _timings).State;

        var step = CurtainRule.Tick(state, CurtainFront.Target, _t0.AddSeconds(1.5), _timings);

        step.Actions.ShouldBe(CurtainActions.None);
        step.State.Phase.ShouldBe(CurtainPhase.Covering);
    }

    [Theory]
    [InlineData(CurtainKind.Connect)]
    [InlineData(CurtainKind.Close)]
    [InlineData(CurtainKind.GameEnded)]
    [InlineData(CurtainKind.BackToPlaynite)]
    public void Limite_estourado_sai_com_aviso(CurtainKind kind)
    {
        var state = Open(kind);

        var step = CurtainRule.Tick(state, CurtainFront.Other, state.Deadline, _timings);

        step.Actions.ShouldBe(CurtainActions.Hide | CurtainActions.NoticeTimeout);
        step.State.ShouldBe(CurtainState.Hidden);
    }

    [Theory]
    [InlineData(CurtainKind.Connect)]
    [InlineData(CurtainKind.Launch)]
    [InlineData(CurtainKind.Close)]
    [InlineData(CurtainKind.BackToPlaynite)]
    public void Uma_pergunta_na_frente_faz_a_cortina_sair_na_hora_sem_aviso(CurtainKind kind)
    {
        var state = Open(kind);

        var step = CurtainRule.Tick(state, CurtainFront.Question, _t0.AddSeconds(1), _timings);

        step.Actions.ShouldBe(CurtainActions.Hide);
        step.State.ShouldBe(CurtainState.Hidden);
    }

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
    public void Iniciar_sem_janela_ate_o_limite_volta_ao_Playnite_com_aviso()
    {
        var state = Open(CurtainKind.Launch);

        var step = CurtainRule.Tick(state, CurtainFront.Other, state.Deadline, _timings);

        step.Actions.ShouldBe(CurtainActions.FocusPlaynite | CurtainActions.NoticeTimeout | CurtainActions.UpdateContent);
        step.State.Kind.ShouldBe(CurtainKind.BackToPlaynite);
        step.State.Deadline.ShouldBe(state.Deadline + _timings.BackToPlaynite);
    }

    [Fact]
    public void Inicio_cancelado_volta_ao_Playnite_sem_aviso()
    {
        var state = Open(CurtainKind.Launch);

        var step = CurtainRule.Cancelled(state, _t0.AddSeconds(2), _timings);

        step.Actions.ShouldBe(CurtainActions.FocusPlaynite | CurtainActions.UpdateContent);
        step.State.Kind.ShouldBe(CurtainKind.BackToPlaynite);
    }

    [Fact]
    public void Cancelado_fora_de_um_inicio_e_ignorado()
    {
        var state = Open(CurtainKind.Connect);

        CurtainRule.Cancelled(state, _t0.AddSeconds(2), _timings).Actions.ShouldBe(CurtainActions.None);
        CurtainRule.Cancelled(CurtainState.Hidden, _t0, _timings).Actions.ShouldBe(CurtainActions.None);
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
    public void Fim_da_transmissao_cobrindo_tira_a_cortina()
    {
        CurtainRule.End(Open(CurtainKind.Connect)).Actions.ShouldBe(CurtainActions.Hide);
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

    [Fact]
    public void Leitura_com_a_cortina_oculta_nao_faz_nada()
    {
        var step = CurtainRule.Tick(CurtainState.Hidden, CurtainFront.KnownLauncher, _t0, _timings);

        step.Actions.ShouldBe(CurtainActions.None);
        step.State.ShouldBe(CurtainState.Hidden);
    }

    // I43b (ADR 0068): one curtain from the A to the end of the stream.
    [Fact]
    public void Encerrar_sessao_nao_espera_janela_nenhuma() =>
        CurtainRule.TargetOf(CurtainKind.EndSession).ShouldBe(CurtainTarget.None);

    [Theory]
    [InlineData(CurtainKind.GameEnded)]
    [InlineData(CurtainKind.Close)]
    [InlineData(CurtainKind.Launch)]
    public void Avisos_do_jogo_nao_trocam_a_cortina_de_encerrar(CurtainKind kind)
    {
        var ending = Open(CurtainKind.EndSession);

        var step = CurtainRule.Open(ending, kind, _t0.AddSeconds(3), _timings);

        step.ShouldBe(new CurtainStep(ending, CurtainActions.None));
    }

    [Fact]
    public void Uma_transmissao_nova_toma_o_lugar_da_cortina_de_encerrar() =>
        CurtainRule.Open(Open(CurtainKind.EndSession), CurtainKind.Connect, _t0.AddSeconds(3), _timings).State.Kind.ShouldBe(CurtainKind.Connect);

    [Fact]
    public void Encerrando_a_loja_so_e_minimizada_e_nunca_vira_pergunta()
    {
        var state = Open(CurtainKind.EndSession);
        for (int second = 1; second <= 20; second++)
        {
            var step = CurtainRule.Tick(state, CurtainFront.KnownLauncher, _t0.AddSeconds(second), _timings);
            step.Actions.ShouldBe(CurtainActions.MinimizeFront);
            state = step.State;
        }
    }

    [Fact]
    public void Encerrando_uma_pergunta_na_frente_tira_a_cortina() =>
        CurtainRule.Tick(Open(CurtainKind.EndSession), CurtainFront.Question, _t0.AddSeconds(2), _timings).Actions.ShouldBe(CurtainActions.Hide);

    [Fact]
    public void Fim_da_transmissao_segura_a_cortina_de_encerrar_mais_um_pouco_e_ela_sai_sem_aviso()
    {
        var ended = _t0.AddSeconds(10);
        var step = CurtainRule.StreamEnded(Open(CurtainKind.EndSession), ended, _timings);
        step.Actions.ShouldBe(CurtainActions.None);

        CurtainRule.Tick(step.State, CurtainFront.Other, ended + _timings.EndTail - TimeSpan.FromMilliseconds(1), _timings).Actions.ShouldBe(CurtainActions.None);
        CurtainRule.Tick(step.State, CurtainFront.Other, ended + _timings.EndTail, _timings).Actions.ShouldBe(CurtainActions.Hide);
    }

    // I43c: the person left by Playnite's own menu.
    [Fact]
    public void Playnite_que_saiu_sozinho_cobre_ate_depois_do_fim_da_transmissao()
    {
        var left = Open(CurtainKind.PlayniteLeft);

        CurtainRule.TargetOf(CurtainKind.PlayniteLeft).ShouldBe(CurtainTarget.Playnite);
        CurtainRule.Open(left, CurtainKind.GameEnded, _t0.AddSeconds(1), _timings).Actions.ShouldBe(CurtainActions.None);
        var ended = CurtainRule.StreamEnded(left, _t0.AddSeconds(6), _timings);
        ended.Actions.ShouldBe(CurtainActions.None);
        ended.State.Deadline.ShouldBe(_t0.AddSeconds(6) + _timings.EndTail);
    }

    [Fact]
    public void Playnite_que_reabriu_tira_a_cortina()
    {
        var state = CurtainRule.Tick(Open(CurtainKind.PlayniteLeft), CurtainFront.Target, _t0.AddSeconds(3), _timings).State;

        CurtainRule.Tick(state, CurtainFront.Target, _t0.AddSeconds(4), _timings).Actions.ShouldBe(CurtainActions.Hide);
    }

    [Fact]
    public void Fim_da_transmissao_tira_as_outras_cortinas_na_hora() =>
        CurtainRule.StreamEnded(Open(CurtainKind.GameEnded), _t0.AddSeconds(1), _timings).Actions.ShouldBe(CurtainActions.Hide);

    [Fact]
    public void Encerrar_que_nunca_termina_sai_no_limite_com_aviso() =>
        CurtainRule.Tick(Open(CurtainKind.EndSession), CurtainFront.Other, _t0 + _timings.EndSession, _timings)
            .Actions.ShouldBe(CurtainActions.Hide | CurtainActions.NoticeTimeout);

    // D-CORTINA-JANELA-NA-FRENTE: the game left 13 s after the request and its error report stayed in front.
    [Fact]
    public void A_game_that_left_late_brings_the_limit_down_and_asks_for_Playnite()
    {
        var lingering = CurtainRule.Linger(Open(CurtainKind.Close), _timings);
        var left = _t0.AddSeconds(13);

        var step = CurtainRule.GameLeft(lingering, left, _timings);

        step.Actions.ShouldBe(CurtainActions.FocusPlaynite);
        step.State.Deadline.ShouldBe(left + _timings.BackToPlaynite);
        step.State.Deadline.ShouldBeLessThan(lingering.Deadline);
    }

    [Fact]
    public void A_game_that_left_at_once_keeps_the_limit_of_the_request()
    {
        var closing = Open(CurtainKind.Close);

        CurtainRule.GameLeft(closing, _t0.AddSeconds(1), _timings).State.Deadline.ShouldBe(closing.Deadline);
    }

    [Theory]
    [InlineData(CurtainKind.Connect)]
    [InlineData(CurtainKind.Launch)]
    [InlineData(CurtainKind.GameEnded)]
    [InlineData(CurtainKind.EndSession)]
    public void A_game_that_left_only_matters_to_the_curtain_of_a_close_request(CurtainKind kind)
    {
        var state = Open(kind);

        CurtainRule.GameLeft(state, _t0.AddSeconds(1), _timings).ShouldBe(new CurtainStep(state, CurtainActions.None));
    }

    [Fact]
    public void A_window_left_in_front_after_the_game_left_is_answered_with_Playnite_once_a_second()
    {
        var state = CurtainRule.GameLeft(Open(CurtainKind.Close), _t0, _timings).State;
        List<int> asked = [];

        for (int ms = 250; ms <= 3000; ms += 250)
        {
            var step = CurtainRule.Tick(state, CurtainFront.Other, _t0.AddMilliseconds(ms), _timings);
            state = step.State;
            if (step.Actions == CurtainActions.FocusPlaynite)
            {
                asked.Add(ms);
            }
        }

        asked.ShouldBe([1000, 2000, 3000]);
    }

    [Fact]
    public void Nothing_is_asked_while_the_game_is_still_closing() =>
        CurtainRule.Tick(Open(CurtainKind.Close), CurtainFront.Other, _t0.AddSeconds(5), _timings).Actions.ShouldBe(CurtainActions.None);

    [Fact]
    public void Playnite_not_ready_or_a_window_of_this_app_is_left_alone()
    {
        var state = CurtainRule.GameLeft(Open(CurtainKind.Close), _t0, _timings).State;

        CurtainRule.Tick(state, CurtainFront.NotInTheWay, _t0.AddSeconds(5), _timings).Actions.ShouldBe(CurtainActions.None);
    }

    [Fact]
    public void The_wait_for_the_stopped_notice_ends_some_time_after_the_game_left()
    {
        var closing = Open(CurtainKind.Close);
        CurtainRule.AwaitsStopped(closing, _t0.AddSeconds(40), _timings).ShouldBeTrue("the game is still there");

        var left = CurtainRule.GameLeft(closing, _t0, _timings).State;
        CurtainRule.AwaitsStopped(left, _t0.AddSeconds(7.4), _timings).ShouldBeTrue("the slowest notice ever measured");
        CurtainRule.AwaitsStopped(left, _t0 + _timings.StoppedNotice, _timings).ShouldBeFalse();
    }

    private static CurtainState Open(CurtainKind kind) => CurtainRule.Open(CurtainState.Hidden, kind, _t0, _timings).State;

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

    [Theory]
    [InlineData(CurtainKind.Close, true)]
    [InlineData(CurtainKind.GameEnded, true)]
    [InlineData(CurtainKind.EndSession, true)]
    [InlineData(CurtainKind.PlayniteLeft, true)]
    [InlineData(CurtainKind.Launch, false)]
    [InlineData(CurtainKind.Connect, false)]
    public void Only_a_game_that_is_going_away_is_covered_without_a_fade(CurtainKind kind, bool atOnce) =>
        CurtainRule.EntersAtOnce(kind).ShouldBe(atOnce);
}

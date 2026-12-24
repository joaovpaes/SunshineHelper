using Shouldly;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Domain.Tests.Transitions;

/// <summary>The rule of the curtain on its own: opening, the way out and its limits. A store in the way is in
/// <see cref="CurtainRuleLauncherTests"/>, and the end of the session in <see cref="CurtainRuleEndSessionTests"/>.</summary>
public sealed class CurtainRuleTests : CurtainRuleTest
{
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
    public void Fim_da_transmissao_cobrindo_tira_a_cortina()
    {
        CurtainRule.End(Open(CurtainKind.Connect)).Actions.ShouldBe(CurtainActions.Hide);
    }

    [Fact]
    public void Leitura_com_a_cortina_oculta_nao_faz_nada()
    {
        var step = CurtainRule.Tick(CurtainState.Hidden, CurtainFront.KnownLauncher, _t0, _timings);

        step.Actions.ShouldBe(CurtainActions.None);
        step.State.ShouldBe(CurtainState.Hidden);
    }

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

    // CE1: the game without a window is ended 45 s after it went, and the usual limit may come before.
    [Fact]
    public void The_curtain_waits_for_the_app_to_end_a_stuck_game()
    {
        var lingering = CurtainRule.Linger(Open(CurtainKind.Close), _timings);
        var endsBy = lingering.Deadline.AddSeconds(14);

        var state = CurtainRule.GameEnds(lingering, endsBy);

        CurtainRule.Tick(state, CurtainFront.Other, lingering.Deadline, _timings).State.Phase.ShouldNotBe(CurtainPhase.Hidden);
        CurtainRule.Tick(state, CurtainFront.Other, endsBy + _timings.StuckGame, _timings).State.Phase.ShouldBe(CurtainPhase.Hidden);
        CurtainRule.Tick(CurtainRule.GameEnds(state, null), CurtainFront.Other, lingering.Deadline, _timings).State.Phase.ShouldBe(CurtainPhase.Hidden);
    }

    [Fact]
    public void A_stuck_game_that_left_gives_the_curtain_its_usual_way_back()
    {
        var state = CurtainRule.GameEnds(CurtainRule.Linger(Open(CurtainKind.Close), _timings), _t0.AddSeconds(60));
        var left = _t0.AddSeconds(30);

        state = CurtainRule.GameLeft(state, left, _timings).State;

        CurtainRule.GameEnds(state, _t0.AddSeconds(60)).ShouldBe(state);
        CurtainRule.Tick(state, CurtainFront.Other, left + _timings.BackToPlaynite, _timings).State.Phase.ShouldBe(CurtainPhase.Hidden);
    }

    [Theory]
    [InlineData(CurtainKind.Connect)]
    [InlineData(CurtainKind.Launch)]
    [InlineData(CurtainKind.GameEnded)]
    [InlineData(CurtainKind.EndSession)]
    public void A_stuck_game_only_holds_the_curtain_of_a_close_request(CurtainKind kind) =>
        CurtainRule.GameEnds(Open(kind), _t0.AddSeconds(60)).ShouldBe(Open(kind));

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

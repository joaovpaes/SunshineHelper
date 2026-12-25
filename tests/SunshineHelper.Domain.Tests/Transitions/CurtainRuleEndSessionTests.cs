using Shouldly;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Domain.Tests.Transitions;

/// <summary>The rule of the two curtains that lead out of the stream: "End session" and the person leaving Playnite.</summary>
public sealed class CurtainRuleEndSessionTests : CurtainRuleTest
{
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

    // CE3c: something else has to close, so the curtain of "End session" goes on from there, with its own time.
    [Fact]
    public void What_is_left_after_Playnite_continues_under_the_same_picture()
    {
        CurtainStep step = CurtainRule.Open(Open(CurtainKind.PlayniteLeft), CurtainKind.EndSession, _t0.AddSeconds(11), _timings);

        step.Actions.ShouldBe(CurtainActions.UpdateContent);
        step.State.ShouldBe(Open(CurtainKind.EndSession) with { Deadline = _t0.AddSeconds(11) + _timings.EndSession });
    }

    // "End session" twice is one ending: the second gives no more time.
    [Fact]
    public void The_curtain_of_End_session_does_not_begin_again()
    {
        CurtainState ending = Open(CurtainKind.EndSession);

        CurtainRule.Open(ending, CurtainKind.EndSession, _t0.AddSeconds(11), _timings).ShouldBe(new CurtainStep(ending, CurtainActions.None));
    }

    [Fact]
    public void After_the_stream_the_curtain_of_who_left_keeps_its_own_end()
    {
        CurtainState over = CurtainRule.StreamEnded(Open(CurtainKind.PlayniteLeft), _t0.AddSeconds(6), _timings).State;

        CurtainRule.Open(over, CurtainKind.EndSession, _t0.AddSeconds(7), _timings).ShouldBe(new CurtainStep(over, CurtainActions.None));
        CurtainRule.Open(Open(CurtainKind.EndSession), CurtainKind.PlayniteLeft, _t0.AddSeconds(7), _timings).Actions.ShouldBe(CurtainActions.None);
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
}

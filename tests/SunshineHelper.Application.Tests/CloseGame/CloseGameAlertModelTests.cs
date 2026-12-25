using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Tests.Controller;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

public class CloseGameAlertModelTests
{
    private static readonly TimeSpan _hold = TimeSpan.FromSeconds(5);

    private readonly ManualTimeProvider _time = new();
    private readonly CloseGameAlertModel _model;
    private int _changes;

    public CloseGameAlertModelTests()
    {
        _model = new CloseGameAlertModel(_time);
        _model.Changed += () => _changes++;
    }

    private void Wait(int milliseconds) => _time.AdvanceMilliseconds(milliseconds);

    private void HoldUntilDone()
    {
        _model.HoldStarted("Game", _hold);
        Wait(5000);
        _model.HoldCompleted();
    }

    [Fact]
    public void Encerrar_a_sessao_mostra_que_esta_fechando_e_some_quando_da_certo()
    {
        _model.EndSessionStarted();
        Wait(35_000);
        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.EndingSession);

        _model.EndSessionCompleted(new EndSessionOutcome(EndSessionResult.Ended));

        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);
    }

    [Fact]
    public void Encerrar_a_sessao_que_para_no_meio_diz_por_que_durante_8_segundos()
    {
        _model.EndSessionStarted();

        _model.EndSessionCompleted(new EndSessionOutcome(EndSessionResult.GameStillOpen, "Game"));

        var view = _model.Snapshot();
        view.Kind.ShouldBe(CloseGameAlertKind.EndSessionStopped);
        view.EndSession.ShouldBe(EndSessionResult.GameStillOpen);
        view.GameName.ShouldBe("Game");
        Wait(8000);
        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);
    }

    // The person chose it on the curtain (CE1c): nothing to tell.
    [Theory]
    [InlineData(EndSessionResult.GameKept)]
    [InlineData(EndSessionResult.StreamKept)]
    public void Ending_the_session_and_choosing_to_see_what_is_open_says_nothing(EndSessionResult result)
    {
        _model.EndSessionStarted();

        _model.EndSessionCompleted(new EndSessionOutcome(result, "Game"));

        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);
    }

    [Fact]
    public void Combo_segurado_enquanto_a_sessao_encerra_fica_com_o_aviso()
    {
        _model.EndSessionStarted();
        _model.HoldStarted("Game", _hold);
        Wait(600);

        _model.EndSessionCompleted(new EndSessionOutcome(EndSessionResult.PlayniteStillOpen));

        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Holding);
    }

    [Fact]
    public void O_aviso_segurando_traz_os_botoes_do_combo_para_desenhar_os_glifos()
    {
        var combo = GamepadButtons.Back | GamepadButtons.Y;

        _model.HoldStarted("Game", _hold, combo);
        Wait(600);

        var view = _model.Snapshot();
        view.Kind.ShouldBe(CloseGameAlertKind.Holding);
        view.Combo.ShouldBe(combo);
    }

    [Fact]
    public void Jogo_que_fecha_depois_do_nao_fechou_troca_o_aviso_para_fechado()
    {
        HoldUntilDone();
        _model.Completed(new CloseGameOutcome(CloseGameResult.AwaitingConfirmation, "Game"));
        Wait(3000);

        _model.ClosedLate("Game");

        var view = _model.Snapshot();
        view.Kind.ShouldBe(CloseGameAlertKind.Result);
        view.Result.ShouldBe(CloseGameResult.Closed);
        view.GameName.ShouldBe("Game");
        Wait(3999);
        _model.Snapshot().Result.ShouldBe(CloseGameResult.Closed);
        Wait(1);
        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);
    }

    [Fact]
    public void Jogo_que_fecha_depois_do_aviso_sumir_mostra_fechado_de_novo()
    {
        HoldUntilDone();
        _model.Completed(new CloseGameOutcome(CloseGameResult.AwaitingConfirmation, "Game"));
        Wait(5000);
        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);

        _model.ClosedLate("Game");

        _model.Snapshot().Result.ShouldBe(CloseGameResult.Closed);
    }

    // CE1: the game was stuck without a window, and the app ended it (or could not).
    [Theory]
    [InlineData(CloseGameResult.Forced)]
    [InlineData(CloseGameResult.ForceFailed)]
    public void Jogo_preso_resolvido_depois_da_rodada_diz_como_foi(CloseGameResult result)
    {
        HoldUntilDone();
        _model.Completed(new CloseGameOutcome(CloseGameResult.AwaitingConfirmation, "Game"));
        Wait(40000);

        _model.ClosedLate("Game", result);

        _model.Snapshot().Result.ShouldBe(result);
        _model.Snapshot().GameName.ShouldBe("Game");
    }

    // CE1b: the curtain covers the game and asks; two messages about the same thing would confuse.
    [Fact]
    public void The_card_stays_away_while_the_curtain_speaks_and_comes_back_with_how_it_went()
    {
        HoldUntilDone();
        _model.Completed(new CloseGameOutcome(CloseGameResult.AwaitingConfirmation, "Game", OnCurtain: true));
        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);

        _model.ClosedLate("Game", CloseGameResult.Forced);

        _model.Snapshot().Result.ShouldBe(CloseGameResult.Forced);
    }

    [Fact]
    public void Fechado_tardio_nao_atropela_uma_segurada_nova()
    {
        HoldUntilDone();
        _model.Completed(new CloseGameOutcome(CloseGameResult.AwaitingConfirmation, "Game"));
        _model.HoldStarted("Game", _hold);
        Wait(600);

        _model.ClosedLate("Game");

        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Holding);
    }

    [Fact]
    public void Comeca_escondido()
    {
        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);
    }

    [Fact]
    public void Nos_primeiros_meio_segundo_nada_aparece_mas_o_modelo_esta_ativo()
    {
        _model.IsActive.ShouldBeFalse();

        _model.HoldStarted("Game", _hold);

        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);
        _model.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void Aperto_rapido_cancelado_deixa_de_estar_ativo()
    {
        _model.HoldStarted("Game", _hold);
        Wait(200);

        _model.HoldCancelled();

        _model.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void Resultado_vencido_deixa_de_estar_ativo_depois_do_snapshot()
    {
        HoldUntilDone();
        _model.Completed(new CloseGameOutcome(CloseGameResult.Closed));
        Wait(4000);

        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);

        _model.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void Aperto_rapido_nunca_aparece()
    {
        _model.HoldStarted("Game", _hold);
        Wait(300);
        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);

        _model.HoldCancelled();

        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);
        Wait(100);
        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);
    }

    [Fact]
    public void Aparece_depois_de_meio_segundo_com_o_nome_e_o_progresso()
    {
        _model.HoldStarted("AlphaRecomp", _hold);

        Wait(499);
        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);

        Wait(1);
        var view = _model.Snapshot();
        view.Kind.ShouldBe(CloseGameAlertKind.Holding);
        view.GameName.ShouldBe("AlphaRecomp");
        view.Progress.ShouldBe(0.1, 0.0001);

        Wait(2000);
        _model.Snapshot().Progress.ShouldBe(0.5, 0.0001);
    }

    [Fact]
    public void Segurando_diz_quanto_falta_para_a_barra_animar_ate_o_fim()
    {
        _model.HoldStarted("Game", _hold);

        Wait(2000);

        var view = _model.Snapshot();
        view.Remaining.ShouldBe(_hold - TimeSpan.FromMilliseconds(2000));
    }

    [Fact]
    public void Progresso_nunca_passa_de_um()
    {
        _model.HoldStarted("Game", _hold);

        Wait(9000);

        _model.Snapshot().Progress.ShouldBe(1.0);
    }

    [Fact]
    public void Tempo_de_segurar_zero_mostra_a_barra_cheia()
    {
        _model.HoldStarted("Game", TimeSpan.Zero);
        Wait(600);

        _model.Snapshot().Progress.ShouldBe(1.0);
    }

    [Fact]
    public void Soltar_depois_de_aparecer_mostra_cancelado_e_some()
    {
        _model.HoldStarted("Game", _hold);
        Wait(2000);

        _model.HoldCancelled();

        var view = _model.Snapshot();
        view.Kind.ShouldBe(CloseGameAlertKind.Cancelled);
        view.GameName.ShouldBe("Game");

        Wait(1499);
        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Cancelled);
        Wait(1);
        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);
    }

    [Fact]
    public void Segurar_de_novo_durante_o_cancelado_recomeca_a_contagem()
    {
        _model.HoldStarted("Game", _hold);
        Wait(2000);
        _model.HoldCancelled();

        _model.HoldStarted("Game", _hold);
        Wait(100);
        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);

        Wait(500);
        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Holding);
    }

    [Fact]
    public void Completar_a_segurada_mostra_fechando_ate_o_resultado()
    {
        HoldUntilDone();

        var view = _model.Snapshot();
        view.Kind.ShouldBe(CloseGameAlertKind.Working);
        view.Progress.ShouldBe(1.0);

        Wait(20_000);
        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Working);
    }

    [Fact]
    public void Resposta_perdida_nao_deixa_o_aviso_para_sempre()
    {
        HoldUntilDone();

        Wait(30_000);

        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);
    }

    [Theory]
    [InlineData(CloseGameResult.Closed)]
    [InlineData(CloseGameResult.AwaitingConfirmation)]
    [InlineData(CloseGameResult.Forced)]
    [InlineData(CloseGameResult.Protected)]
    [InlineData(CloseGameResult.AmbiguousTarget)]
    [InlineData(CloseGameResult.NotInspectable)]
    [InlineData(CloseGameResult.AccessDenied)]
    [InlineData(CloseGameResult.ForceFailed)]
    public void Resultados_que_importam_aparecem_por_quatro_segundos(CloseGameResult result)
    {
        HoldUntilDone();

        _model.Completed(new CloseGameOutcome(result, "bravo.exe"));

        var view = _model.Snapshot();
        view.Kind.ShouldBe(CloseGameAlertKind.Result);
        view.Result.ShouldBe(result);
        view.GameName.ShouldBe("bravo.exe");

        Wait(3999);
        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Result);
        Wait(1);
        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);
    }

    [Theory]
    [InlineData(CloseGameResult.Disabled)]
    [InlineData(CloseGameResult.NoSession)]
    [InlineData(CloseGameResult.Busy)]
    [InlineData(CloseGameResult.CoolingDown)]
    [InlineData(CloseGameResult.NoTarget)]
    public void Resultados_sem_o_que_dizer_ficam_escondidos(CloseGameResult result)
    {
        HoldUntilDone();

        _model.Completed(new CloseGameOutcome(result));

        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);
    }

    [Fact]
    public void Resultado_sem_nome_guarda_o_nome_de_quando_comecou()
    {
        HoldUntilDone();

        _model.Completed(new CloseGameOutcome(CloseGameResult.Closed));

        _model.Snapshot().GameName.ShouldBe("Game");
    }

    [Fact]
    public void Resultado_sem_segurada_completa_e_ignorado()
    {
        _model.Completed(new CloseGameOutcome(CloseGameResult.Closed));

        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);
    }

    [Fact]
    public void Cancelar_ou_completar_sem_estar_segurando_nao_faz_nada()
    {
        _model.HoldCancelled();
        _model.HoldCompleted();

        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);
        _changes.ShouldBe(0);
    }

    [Fact]
    public void Fim_da_sessao_esconde_tudo()
    {
        HoldUntilDone();

        _model.Reset();

        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);
    }

    [Fact]
    public void Reset_sem_nada_na_tela_nao_avisa_mudanca()
    {
        _model.Reset();

        _changes.ShouldBe(0);
    }

    [Fact]
    public void Cada_evento_avisa_a_mudanca()
    {
        _model.HoldStarted("Game", _hold);
        Wait(5000);
        _model.HoldCompleted();
        _model.Completed(new CloseGameOutcome(CloseGameResult.Closed));
        _model.Reset();

        _changes.ShouldBe(4);
    }

    [Fact]
    public void Outcome_nulo_e_recusado()
    {
        Should.Throw<ArgumentNullException>(() => _model.Completed(null!));
    }

    [Fact]
    public void Uma_rodada_do_overlay_vai_direto_para_trabalhando_e_marca_a_origem()
    {
        _model.RoundStartedFromOverlay(null);

        CloseGameAlertView view = _model.Snapshot();
        view.Kind.ShouldBe(CloseGameAlertKind.Working);
        view.FromOverlay.ShouldBeTrue();
    }

    [Theory]
    [InlineData(CloseGameResult.NoTarget)]
    [InlineData(CloseGameResult.NoSession)]
    [InlineData(CloseGameResult.Busy)]
    public void Do_overlay_o_que_nao_achou_ou_nao_fez_tambem_aparece(CloseGameResult result)
    {
        _model.RoundStartedFromOverlay(null);

        _model.Completed(new CloseGameOutcome(result));

        CloseGameAlertView view = _model.Snapshot();
        view.Kind.ShouldBe(CloseGameAlertKind.Result);
        view.Result.ShouldBe(result);
        view.FromOverlay.ShouldBeTrue();
    }

    [Fact]
    public void Com_a_cortina_o_cartao_de_encerrando_nao_aparece_mas_o_motivo_da_parada_sim()
    {
        _model.EndSessionStarted(covered: true);
        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);

        _model.EndSessionCompleted(new EndSessionOutcome(EndSessionResult.GameStillOpen, "Game"));

        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.EndSessionStopped);
    }

    [Fact]
    public void Do_combo_sem_alvo_continua_sem_aparecer()
    {
        HoldUntilDone();

        _model.Completed(new CloseGameOutcome(CloseGameResult.NoTarget));

        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);
    }

    [Fact]
    public void Um_aperto_do_combo_depois_de_uma_rodada_do_overlay_volta_a_falar_do_combo()
    {
        _model.RoundStartedFromOverlay(null);
        _model.Completed(new CloseGameOutcome(CloseGameResult.AwaitingConfirmation, "Game"));

        _model.HoldStarted("Game", _hold);
        Wait(600);

        _model.Snapshot().FromOverlay.ShouldBeFalse();
    }
}

using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Tests.Controller;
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
        _model.HoldStarted("SuperOdysseyRecomp", _hold);

        Wait(499);
        _model.Snapshot().Kind.ShouldBe(CloseGameAlertKind.Hidden);

        Wait(1);
        var view = _model.Snapshot();
        view.Kind.ShouldBe(CloseGameAlertKind.Holding);
        view.GameName.ShouldBe("SuperOdysseyRecomp");
        view.Progress.ShouldBe(0.1, 0.0001);

        Wait(2000);
        _model.Snapshot().Progress.ShouldBe(0.5, 0.0001);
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

        _model.Completed(new CloseGameOutcome(result, "wonder.exe"));

        var view = _model.Snapshot();
        view.Kind.ShouldBe(CloseGameAlertKind.Result);
        view.Result.ShouldBe(result);
        view.GameName.ShouldBe("wonder.exe");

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
}

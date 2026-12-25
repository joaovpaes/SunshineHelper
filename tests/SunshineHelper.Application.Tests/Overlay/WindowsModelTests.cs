using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Overlay;

/// <summary>The overlay's Windows screen (docs/adr/0021-tela-janelas-do-overlay.md).</summary>
public class WindowsModelTests
{
    private static readonly DateTimeOffset _start = new(2026, 11, 27, 20, 0, 0, TimeSpan.Zero);

    private static readonly WindowRules _rules = new(
        AppSettings.CreateDefault() with { Launcher = new LauncherSettings { ProcessNames = ["Playnite.FullscreenApp"] } },
        _start);

    private static readonly DesktopWindow _game = Window(1, "Charlie", 5);
    private static readonly DesktopWindow _playnite = Window(2, "Playnite.FullscreenApp", 0);
    private static readonly DesktopWindow _chrome = Window(3, "chrome", -60);

    private static DesktopWindow Window(int id, string name, int minutesAfterStart) =>
        new(id * 10, "Janela " + name, new ProcessIdentity(id, name, _start.AddMinutes(minutesAfterStart)), false, false);

    private static WindowsModel Create() => new([_game, _playnite, _chrome], _rules);

    [Fact]
    public void Comeca_na_primeira_janela_e_move_sem_sair_da_lista()
    {
        var model = Create();

        model.Selected.ShouldBe(_game);
        model.Handle(NavInput.Up).ShouldBe(WindowsRequest.None);
        model.SelectedIndex.ShouldBe(0);

        model.Handle(NavInput.Down);
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Down);

        model.Selected.ShouldBe(_chrome);
        model.Handle(NavInput.Back).ShouldBe(WindowsRequest.Back);
        model.Handle(NavInput.Left).ShouldBe(WindowsRequest.None);
    }

    [Fact]
    public void A_traz_a_janela_selecionada_para_a_frente_sem_pergunta()
    {
        var model = Create();
        model.Handle(NavInput.Down);

        model.Handle(NavInput.Confirm).ShouldBe(WindowsRequest.BringToFront);

        model.Target.ShouldBe(_playnite);
        model.IsBusy.ShouldBeFalse();
    }

    [Fact]
    public void Y_no_que_ja_estava_aberto_tem_pergunta_propria()
    {
        var rules = _rules with { Settings = _rules.Settings with { Features = new FeatureSettings().With(FeatureCatalog.EndOpenedBeforeKey, true) } };
        var model = new WindowsModel([_game, _chrome with { InWindowsFolder = false }], rules);

        model.Handle(NavInput.Y);
        model.Confirming.ShouldBe(WindowAction.End);
        model.ConfirmsOpenedBefore.ShouldBeFalse("the game was opened in the stream");
        model.Handle(NavInput.Back);

        model.Handle(NavInput.Down);
        model.Handle(NavInput.X);
        model.ConfirmsOpenedBefore.ShouldBeFalse("X only asks");
        model.Handle(NavInput.Back);

        model.Handle(NavInput.Y);
        model.Confirming.ShouldBe(WindowAction.End);
        model.ConfirmsOpenedBefore.ShouldBeTrue();
        model.Handle(NavInput.Confirm).ShouldBe(WindowsRequest.End);
        model.ConfirmsOpenedBefore.ShouldBeFalse();
    }

    [Fact]
    public void X_pergunta_antes_e_A_confirma()
    {
        var model = Create();

        model.Handle(NavInput.X).ShouldBe(WindowsRequest.None);

        model.Confirming.ShouldBe(WindowAction.Close);
        model.Target.ShouldBe(_game);
        model.Handle(NavInput.Down).ShouldBe(WindowsRequest.None);
        model.Selected.ShouldBe(_game);

        model.Handle(NavInput.Confirm).ShouldBe(WindowsRequest.Close);
        model.IsBusy.ShouldBeTrue();
        model.Confirming.ShouldBeNull();
        model.Handle(NavInput.Back).ShouldBe(WindowsRequest.None);

        model.ActionFinished();
        model.IsBusy.ShouldBeFalse();
        model.Target.ShouldBeNull();
    }

    [Fact]
    public void Y_pergunta_antes_e_B_cancela()
    {
        var model = Create();

        model.Handle(NavInput.Y);
        model.Confirming.ShouldBe(WindowAction.End);

        model.Handle(NavInput.Back).ShouldBe(WindowsRequest.None);
        model.Confirming.ShouldBeNull();
        model.Target.ShouldBeNull();

        model.Handle(NavInput.Y);
        model.Handle(NavInput.Confirm).ShouldBe(WindowsRequest.End);
    }

    [Fact]
    public void Botao_que_nao_vale_diz_por_que_e_mover_limpa()
    {
        var model = Create();
        model.Handle(NavInput.Down);

        model.Handle(NavInput.X).ShouldBe(WindowsRequest.None);

        model.Confirming.ShouldBeNull();
        model.Refused.ShouldBe(WindowActionBlock.Launcher);
        model.RefusedAction.ShouldBe(WindowAction.Close);

        model.Handle(NavInput.Down);
        model.Refused.ShouldBe(WindowActionBlock.None);
        model.RefusedAction.ShouldBeNull();

        model.Handle(NavInput.Y);
        model.Refused.ShouldBe(WindowActionBlock.StartedBeforeSession);
        model.Handle(NavInput.X);
        model.Confirming.ShouldBe(WindowAction.Close);
        model.Refused.ShouldBe(WindowActionBlock.None);
    }

    [Fact]
    public void Diz_o_que_vale_em_cada_janela_e_as_etiquetas()
    {
        var model = Create();

        model.CanDo(WindowAction.End, _game).ShouldBeTrue();
        model.CanDo(WindowAction.Close, _playnite).ShouldBeFalse();
        model.CanDo(WindowAction.BringToFront, _playnite).ShouldBeTrue();
        model.TagsOf(_chrome).ShouldBe(WindowTags.StartedBeforeSession);
    }

    [Fact]
    public void Atualizar_mantem_a_mesma_janela_selecionada()
    {
        var model = Create();
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Down);

        model.Update([_chrome, _game], _rules);

        model.Selected.ShouldBe(_chrome);
        model.SelectedIndex.ShouldBe(0);
    }

    [Fact]
    public void Atualizar_sem_a_janela_selecionada_fica_no_mesmo_lugar()
    {
        var model = Create();
        model.Handle(NavInput.Down);
        model.Handle(NavInput.Down);

        model.Update([_game], _rules);

        model.Selected.ShouldBe(_game);
    }

    [Fact]
    public void Pergunta_sobre_janela_que_sumiu_some()
    {
        var model = Create();
        model.Handle(NavInput.X);

        model.Update([_playnite, _chrome], _rules);

        model.Confirming.ShouldBeNull();
        model.Target.ShouldBeNull();
    }

    [Fact]
    public void Pergunta_continua_se_a_janela_ainda_existe()
    {
        var model = Create();
        model.Handle(NavInput.X);

        model.Update([_chrome, _game], new WindowRules(_rules.Settings, null));

        model.Confirming.ShouldBe(WindowAction.Close);
        model.Rules.SessionStartedAt.ShouldBeNull();
    }

    [Fact]
    public void Lista_vazia_nao_faz_nada()
    {
        var model = new WindowsModel([], _rules);

        model.Selected.ShouldBeNull();
        model.Handle(NavInput.Down).ShouldBe(WindowsRequest.None);
        model.Handle(NavInput.Confirm).ShouldBe(WindowsRequest.None);
        model.Handle(NavInput.X).ShouldBe(WindowsRequest.None);
        model.Confirming.ShouldBeNull();

        model.Update([], _rules);
        model.SelectedIndex.ShouldBe(0);
    }

    [Fact]
    public void Argumentos_nulos_sao_recusados()
    {
        Should.Throw<ArgumentNullException>(() => new WindowsModel(null!, _rules));
        Should.Throw<ArgumentNullException>(() => new WindowsModel([], null!));
        var model = Create();
        Should.Throw<ArgumentNullException>(() => model.Update(null!, _rules));
        Should.Throw<ArgumentNullException>(() => model.Update([], null!));
    }
}

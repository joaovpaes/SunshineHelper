using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Controller;

/// <summary>The Controle screen inside the overlay (docs/adr/0020-combos-por-perfil-e-gravacao-pelo-overlay.md, J3).</summary>
public class OverlayModelControlTests
{
    private static AppSettings Settings() => AppSettings.CreateDefault() with
    {
        Controller = new ControllerSettings { CloseGame = new CloseGameSettings { Enabled = true } },
    };

    private static OverlayModel WithControl()
    {
        var model = new OverlayModel();
        model.ConfigureControl(new ControlModel(Settings(), null));
        return model;
    }

    private static void OpenControl(OverlayModel model)
    {
        model.Selected.ShouldBe(OverlayItem.Control);
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.None);
        model.Screen.ShouldBe(OverlayScreen.Control);
    }

    [Fact]
    public void Sem_dados_o_item_Controle_nao_esta_disponivel()
    {
        var model = new OverlayModel();

        model.IsAvailable(OverlayItem.Control).ShouldBeFalse();
        model.Control.ShouldBeNull();
        model.ControlSuspendsCombos.ShouldBeFalse();
    }

    [Fact]
    public void Com_dados_o_item_Controle_fica_disponivel_e_e_o_primeiro_da_lista_que_funciona()
    {
        var model = WithControl();

        model.IsAvailable(OverlayItem.Control).ShouldBeTrue();
        model.Selected.ShouldBe(OverlayItem.Control);
    }

    [Fact]
    public void A_abre_a_tela_e_B_volta_para_o_inicio()
    {
        var model = WithControl();
        OpenControl(model);

        model.Handle(NavInput.Back).ShouldBe(OverlayRequest.None);

        model.Screen.ShouldBe(OverlayScreen.Home);
    }

    [Fact]
    public void Mudar_o_tempo_pede_para_salvar_e_ignora_os_botoes_ate_terminar()
    {
        var model = WithControl();
        OpenControl(model);

        model.Handle(NavInput.Right).ShouldBe(OverlayRequest.SaveControl);
        model.Handle(NavInput.Back).ShouldBe(OverlayRequest.None);
        model.Screen.ShouldBe(OverlayScreen.Control);

        model.ControlSaveFinished(succeeded: true);

        model.Handle(NavInput.Back);
        model.Screen.ShouldBe(OverlayScreen.Home);
    }

    [Fact]
    public void Gravando_os_combos_ficam_suspensos_e_a_leitura_vai_para_a_gravacao()
    {
        var model = WithControl();
        OpenControl(model);
        var control = model.Control.ShouldNotBeNull();
        while (control.SelectedRow.Kind != ControlRowKind.RecordForAll)
        {
            model.Handle(NavInput.Down);
        }

        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.None);

        model.ControlSuspendsCombos.ShouldBeTrue();
        model.FeedControl(new GamepadSample(true, GamepadButtons.None)).ShouldBe(OverlayRequest.None);
        control.Recording.ShouldNotBeNull().Stage.ShouldBe(ComboRecordingStage.Waiting);

        model.FeedControl(new GamepadSample(false, GamepadButtons.None)).ShouldBe(OverlayRequest.None);
        model.ControlSuspendsCombos.ShouldBeFalse();
    }

    [Fact]
    public void Ler_o_controle_fora_da_tela_Controle_nao_faz_nada()
    {
        var model = WithControl();

        model.FeedControl(new GamepadSample(true, GamepadButtons.A)).ShouldBe(OverlayRequest.None);
    }

    [Fact]
    public void Restaurar_agora_tira_a_tela_Controle()
    {
        var model = WithControl();

        model.MarkRestored();

        model.IsAvailable(OverlayItem.Control).ShouldBeFalse();
        model.Screen.ShouldBe(OverlayScreen.Home);
    }
}

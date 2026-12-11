using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Controller;

/// <summary>The Windows screen inside the overlay (docs/adr/0021-tela-janelas-do-overlay.md, K1).</summary>
public class OverlayModelWindowsTests
{
    private static readonly DateTimeOffset _start = new(2026, 11, 27, 20, 0, 0, TimeSpan.Zero);
    private static readonly DesktopWindow _game = new(10, "Jogo", new ProcessIdentity(1, "Charlie", _start.AddMinutes(1)), false, false);

    private static OverlayModel WithWindows()
    {
        var model = new OverlayModel();
        model.ConfigureWindows(new WindowsModel([_game], new WindowRules(AppSettings.CreateDefault(), _start)));
        return model;
    }

    private static void Open(OverlayModel model)
    {
        model.Selected.ShouldBe(OverlayItem.Windows);
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.None);
        model.Screen.ShouldBe(OverlayScreen.Windows);
    }

    [Fact]
    public void Sem_lista_Janelas_continua_indisponivel()
    {
        var model = new OverlayModel();

        model.IsAvailable(OverlayItem.Windows).ShouldBeFalse();
        model.PendingWindow.ShouldBeNull();
    }

    [Fact]
    public void Com_lista_abre_e_B_volta()
    {
        var model = WithWindows();
        model.IsAvailable(OverlayItem.Windows).ShouldBeTrue();
        Open(model);

        model.Handle(NavInput.Back);

        model.Screen.ShouldBe(OverlayScreen.Home);
    }

    [Fact]
    public void Os_pedidos_da_tela_chegam_ao_overlay_com_a_janela()
    {
        var model = WithWindows();
        Open(model);

        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.BringWindowToFront);
        model.PendingWindow.ShouldBe(_game);

        model.Handle(NavInput.X);
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.CloseWindow);
        model.Windows!.ActionFinished();

        model.Handle(NavInput.Y);
        model.Handle(NavInput.Confirm).ShouldBe(OverlayRequest.EndWindow);
        model.PendingWindow.ShouldBe(_game);
    }

    [Fact]
    public void Restaurar_agora_nao_tira_a_tela_Janelas()
    {
        var model = WithWindows();

        model.MarkRestored();

        model.IsAvailable(OverlayItem.Windows).ShouldBeTrue();
    }
}

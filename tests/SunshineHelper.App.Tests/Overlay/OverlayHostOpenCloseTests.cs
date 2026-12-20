using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>How the overlay opens and closes today (ROADMAP PC2a).</summary>
public sealed class OverlayHostOpenCloseTests : OverlayHostTest
{
    [Fact]
    public void Abrir_le_o_jogo_antes_da_janela_toma_o_foco_e_pausa()
    {
        Start();

        Host.Open();

        Journal.ShouldBe(["read:game-front", "surface:open:focus", "focus:overlay", "freeze:200"]);
        Host.IsOpen.ShouldBeTrue();
        Frame.Running.ShouldBeTrue();
        Logged("took the focus (first request)").ShouldBeTrue();
    }

    [Fact]
    public void Abrir_duas_vezes_nao_faz_nada_de_novo()
    {
        Start();
        Host.Open();
        Journal.Clear();

        Host.Open();

        Journal.ShouldBeEmpty();
    }

    [Fact]
    public void Sem_tomar_o_foco_a_janela_abre_sem_pedir_o_foco()
    {
        Start(pauseGame: false, takeFocus: false);

        Host.Open();

        Journal.ShouldBe(["surface:open:nofocus"]);
    }

    [Fact]
    public void Foco_recusado_so_anota_e_o_overlay_abre_assim_mesmo()
    {
        Start(pauseGame: false);
        Desktop.Refused.Add(FakeOverlayDesktop.OverlayHandle);

        Host.Open();

        Journal.ShouldBe(["read:game-front", "surface:open:focus", "focus:overlay", "read:game-front"]);
        Logged("Windows kept the game in front").ShouldBeTrue();
        Host.IsOpen.ShouldBeTrue();
    }

    [Fact]
    public void Foco_recusado_por_programa_de_administrador_pausa_e_depois_pede_a_frente_a_tarefa()
    {
        Start();
        Env.FocusElevated(Game);
        Desktop.Refused.Add(FakeOverlayDesktop.OverlayHandle);

        Host.Open();

        // D-OVERLAY-ABRIR-ADMIN: no own request over a game that runs as administrator (it always
        // fails); the task is asked for the front at once.
        Journal.ShouldBe(["read:game-front", "surface:open:focus", "read:game-front", "task:Suspend:200", "task:Focus:777"]);
    }

    [Fact]
    public void Sem_pausa_o_jogo_de_administrador_e_lido_antes_da_janela_e_a_frente_vai_direto_a_tarefa()
    {
        // D-OVERLAY-ADMIN-SEM-PAUSA: without the pause the game was not read, so the app asked for the
        // focus itself (~400 ms of failed tries) before the task.
        Start(pauseGame: false);
        Env.FocusElevated(Game);
        Desktop.Refused.Add(FakeOverlayDesktop.OverlayHandle);

        Host.Open();

        Journal.ShouldBe(["read:game-front", "surface:open:focus", "read:game-front", "task:Focus:777"]);
    }

    [Fact]
    public void Relatorio_de_abertura_sai_depois_de_300_ms()
    {
        Start();
        Host.Open();
        Logged("open report:").ShouldBeFalse();

        Clock.Advance(TimeSpan.FromMilliseconds(300));

        Logged("open report: focus=direct; before='Charlie'").ShouldBeTrue();
        Logged("pause=Paused").ShouldBeTrue();
    }

    [Fact]
    public void Fechar_com_B_retoma_o_jogo_e_depois_devolve_o_foco()
    {
        OpenReady();

        Press(GamepadButtons.B);

        Journal.ShouldBe(["surface:close", "unfreeze:200", "focus:2000"]);
        Host.IsOpen.ShouldBeFalse();
        Frame.Running.ShouldBeFalse();
    }

    [Fact]
    public void Fechar_nao_segura_a_animacao_enquanto_o_Windows_devolve_o_foco()
    {
        OpenReady();
        Desktop.SlowFocus = new TaskCompletionSource();

        // Press returns although Windows has not answered: the thread that draws the way out is free.
        Press(GamepadButtons.B);

        Journal.ShouldBe(["surface:close", "unfreeze:200", "focus-async:asked"]);
        Host.IsOpen.ShouldBeTrue();
        Logged("gave the focus back").ShouldBeFalse();

        Desktop.SlowFocus.SetResult();

        Journal.ShouldBe(["surface:close", "unfreeze:200", "focus-async:asked", "focus:2000"]);
        Logged("gave the focus back to the game").ShouldBeTrue();
        Host.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void Fechar_espera_o_botao_soltar_antes_de_retomar()
    {
        OpenReady();
        Services.Gamepad.Held = GamepadButtons.B;
        Step();
        Clock.Advance(TimeSpan.FromSeconds(1));

        Journal.ShouldBe(["surface:close"]);
        Host.IsOpen.ShouldBeTrue();

        Services.Gamepad.Held = GamepadButtons.None;
        Clock.Advance(TimeSpan.FromMilliseconds(16));

        Journal.ShouldBe(["surface:close", "unfreeze:200", "focus:2000"]);
        Host.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void Botao_preso_por_3_s_retoma_o_jogo_assim_mesmo()
    {
        OpenReady();
        Services.Gamepad.Held = GamepadButtons.B;
        Step();

        Clock.Advance(TimeSpan.FromSeconds(3.1));

        Journal.ShouldBe(["surface:close", "unfreeze:200", "focus:2000"]);
        Logged("still held 3 s after closing").ShouldBeTrue();
    }

    [Fact]
    public void Fim_da_transmissao_fecha_o_overlay_sozinho()
    {
        OpenReady();
        SessionStore.Content = null;

        Clock.Advance(TimeSpan.FromSeconds(1));
        Frame.Fire();

        Journal.ShouldBe(["surface:close", "unfreeze:200", "focus:2000"]);
        Host.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void Restaurar_agora_mantem_o_overlay_aberto_mesmo_sem_sessao()
    {
        OpenReady();
        Choose(OverlayItem.Restore);
        Press(GamepadButtons.A);
        SessionStore.Content = null;

        Clock.Advance(TimeSpan.FromSeconds(1));
        Frame.Fire();

        Journal.ShouldBe(["app:restore"]);
        Host.IsOpen.ShouldBeTrue();
        Surface.View!.ToString().ShouldContain("Overlay.Status.Restored");
    }

    [Fact]
    public void Depois_de_restaurar_o_fim_da_transmissao_fecha_o_overlay()
    {
        OpenReady();
        Choose(OverlayItem.Restore);
        Press(GamepadButtons.A);
        SessionStore.Content = null;

        Services.StreamEndCount++;
        Clock.Advance(TimeSpan.FromSeconds(1));
        Frame.Fire();

        Journal.ShouldBe(["app:restore", "surface:close", "unfreeze:200", "focus:2000"]);
        Host.IsOpen.ShouldBeFalse();
    }
}

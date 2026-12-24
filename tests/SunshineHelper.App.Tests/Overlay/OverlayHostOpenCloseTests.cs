using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>How the overlay opens and closes (ROADMAP PC2a; since PV13c always freezing first).</summary>
public sealed class OverlayHostOpenCloseTests : OverlayHostTest
{
    [Fact]
    public void Abrir_le_o_jogo_congela_e_so_entao_mostra_a_janela_e_toma_o_foco()
    {
        Start();

        Host.Open();

        Journal.ShouldBe(["read:game-front", "unlock-key", "freeze:200", "picture", "surface:open:focus", "focus:overlay"]);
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
        Start(exceptGame: true, takeFocus: false);

        Host.Open();

        Journal.ShouldBe(["read:game-front", "surface:open:nofocus"]);
    }

    [Fact]
    public void Foco_recusado_so_anota_e_o_overlay_abre_assim_mesmo()
    {
        Start(exceptGame: true);
        Desktop.Refused.Add(FakeOverlayDesktop.OverlayHandle);

        Host.Open();

        Journal.ShouldBe(["read:game-front", "unlock-key", "surface:open:focus", "focus:overlay", "read:game-front"]);
        Logged("Windows kept the game in front").ShouldBeTrue();
        Host.IsOpen.ShouldBeTrue();
    }

    [Fact]
    public void Jogo_de_administrador_congela_e_traz_o_overlay_numa_so_execucao_da_tarefa()
    {
        Start();
        Env.FocusElevated(Game);
        Desktop.Refused.Add(FakeOverlayDesktop.OverlayHandle);

        Host.Open();

        // D-OVERLAY-ABRIR-ADMIN: no own request over a game that runs as administrator (it always
        // fails); one run of the task freezes it and brings the overlay forward (ADR 0017, section 8).
        Journal.ShouldBe(["read:game-front", "task:SuspendAndFocus:200:777", "surface:open:hidden", "picture", "surface:cover-with", "surface:reveal"]);
    }

    [Fact]
    public void Sem_pausa_o_jogo_de_administrador_e_lido_antes_da_janela_e_a_frente_vai_direto_a_tarefa()
    {
        // D-OVERLAY-ADMIN-SEM-PAUSA: a game in the pause exceptions is still read before the window, so the app
        // never asks for the focus itself (~400 ms of failed tries) before the task.
        Start(exceptGame: true);
        Env.FocusElevated(Game);
        Desktop.Refused.Add(FakeOverlayDesktop.OverlayHandle);

        Host.Open();

        Journal.ShouldBe(["read:game-front", "surface:open:hidden", "surface:reveal", "task:Focus:777"]);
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
    public void Fechar_que_para_no_meio_fica_no_log()
    {
        OpenReady();
        Desktop.OnFocus = () => throw new InvalidOperationException("broken");

        Press(GamepadButtons.B);

        Host.IsOpen.ShouldBeFalse();
        Services.Lines.Contains(DiagnosticLevel.Error, "[9010] close failed in the background: InvalidOperationException: broken").ShouldBeTrue();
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

    [Fact]
    public void A_tick_already_on_its_way_when_it_closes_does_nothing()
    {
        OpenReady();
        Host.Close();
        Clock.Advance(TimeSpan.FromSeconds(10));
        Journal.Clear();
        int lines = Services.Lines.Entries.Count;

        Services.Gamepad.Held = GamepadButtons.A;
        Frame.FireLate();

        Journal.ShouldBeEmpty();
        Services.Lines.Entries.Count.ShouldBe(lines);
        Host.IsOpen.ShouldBeFalse();
    }
}

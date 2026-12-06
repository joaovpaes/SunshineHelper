using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>The pause, the Windows screen, a shortcut and a change of profile as they work today
/// (ROADMAP PC2a).</summary>
public sealed class OverlayHostActionsTests : OverlayHostTest
{
    [Fact]
    public void Pausa_de_10_minutos_acaba_com_o_overlay_aberto()
    {
        OpenReady();

        Clock.Advance(TimeSpan.FromMinutes(10));
        Frame.Fire();

        Journal.ShouldBe(["unfreeze:200"]);
        Host.IsOpen.ShouldBeTrue();
        Surface.View!.ToString().ShouldContain("Overlay.PauseExpired");
    }

    [Fact]
    public void Trazer_o_proprio_jogo_solta_o_botao_retoma_e_so_depois_da_o_foco()
    {
        OpenReady();
        Show(Game, GameWindow);
        Choose(OverlayItem.Windows);
        Journal.Clear();

        Press(GamepadButtons.A);

        Journal.ShouldBe(["unfreeze:200", "restore:2000", "focus:2000", "surface:close"]);
        Host.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void Trazer_outra_janela_mantem_o_jogo_pausado_ate_ele_voltar_para_a_frente()
    {
        OpenReady();
        Show(Other, OtherWindow);
        Choose(OverlayItem.Windows);
        Journal.Clear();

        Press(GamepadButtons.A);

        Journal.ShouldBe(["restore:3000", "focus:3000", "surface:close"]);
        HoldTimer.Running.ShouldBeTrue();

        Desktop.ForegroundProcessId = Other.Id;
        HoldTimer.Fire();
        Journal.ShouldNotContain("unfreeze:200");

        Desktop.ForegroundProcessId = Game.Id;
        HoldTimer.Fire();

        Journal.ShouldContain("unfreeze:200");
        HoldTimer.Running.ShouldBeFalse();
    }

    [Fact]
    public void Foco_recusado_na_janela_escolhida_deixa_o_overlay_aberto()
    {
        OpenReady();
        Show(Other, OtherWindow);
        Desktop.Refused.Add(OtherWindow);
        Choose(OverlayItem.Windows);
        Journal.Clear();

        Press(GamepadButtons.A);

        Journal.ShouldBe(["restore:3000", "focus:3000"]);
        Host.IsOpen.ShouldBeTrue();
        Surface.View!.ToString().ShouldContain("Overlay.Windows.FocusRefused");
        Warned("the overlay stays open").ShouldBeTrue();
    }

    [Theory]
    [InlineData(GamepadButtons.X, "task:Close:200")]
    [InlineData(GamepadButtons.Y, "task:Kill:200")]
    public void Fechar_ou_encerrar_o_jogo_retoma_antes_de_pedir(GamepadButtons button, string request)
    {
        OpenReady();
        Show(Game, GameWindow, elevated: true);
        Choose(OverlayItem.Windows);
        Journal.Clear();

        Press(button);
        Press(GamepadButtons.A);

        Journal.ShouldBe(["unfreeze:200", request]);
        Host.IsOpen.ShouldBeTrue();
    }

    [Fact]
    public void Fechar_outra_janela_mantem_o_jogo_pausado()
    {
        OpenReady();
        var tool = Env.Start(400, "tool", Game.StartedAt);
        Show(tool, OtherWindow, elevated: true);
        Choose(OverlayItem.Windows);
        Journal.Clear();

        Press(GamepadButtons.X);
        Press(GamepadButtons.A);

        Journal.ShouldBe(["task:Close:400"]);
    }

    [Fact]
    public void Atalho_fecha_o_overlay_espera_250_ms_e_so_entao_manda_as_teclas()
    {
        OpenReady();
        Choose(OverlayItem.Shortcuts);
        // The second one: "close window", the first, has a path of its own for administrator games.
        Press(GamepadButtons.DPadDown);
        Journal.Clear();

        Services.Gamepad.Held = GamepadButtons.A;
        Step();
        Services.Gamepad.Held = GamepadButtons.None;
        Clock.Advance(TimeSpan.FromMilliseconds(16));

        Journal.ShouldBe(["surface:close", "unfreeze:200", "focus:2000"]);

        Clock.Advance(TimeSpan.FromMilliseconds(249));
        Journal.ShouldNotContain("keys");

        Clock.Advance(TimeSpan.FromMilliseconds(1));
        Journal[^1].ShouldBe("keys");
    }

    [Fact]
    public void Troca_de_perfil_que_perde_a_frente_pede_a_frente_de_volta_1_s_depois()
    {
        OpenReady();
        Choose(OverlayItem.Profiles);
        Press(GamepadButtons.DPadDown);
        Journal.Clear();
        Press(GamepadButtons.A);
        Desktop.Foreground = OtherWindow;
        Desktop.ForegroundProcessId = Other.Id;

        Journal.ShouldBe(["app:change:quarto"]);

        Clock.Advance(TimeSpan.FromSeconds(1));

        Journal.ShouldBe(["app:change:quarto", "focus:overlay"]);

        Clock.Advance(TimeSpan.FromSeconds(2));
        Logged("in front before the change: 'Hades2'; 1 s after: 'chrome'").ShouldBeTrue();
    }

    [Fact]
    public void Depois_de_fechar_registra_quem_passou_pela_frente()
    {
        OpenReady();
        Press(GamepadButtons.B);

        Clock.Advance(TimeSpan.FromMilliseconds(500));
        Desktop.ForegroundProcessId = Other.Id;
        Clock.Advance(TimeSpan.FromMilliseconds(500));
        Desktop.ForegroundProcessId = Game.Id;
        Clock.Advance(TimeSpan.FromSeconds(6));

        Logged("front trace after the overlay closed: 0 ms 'Hades2'; ").ShouldBeTrue();
        Logged("'chrome'; ").ShouldBeTrue();
    }

    [Fact]
    public void Depois_de_uma_troca_registra_quem_passou_pela_frente()
    {
        OpenReady();
        Choose(OverlayItem.Profiles);
        Press(GamepadButtons.DPadDown);
        Press(GamepadButtons.A);

        Clock.Advance(TimeSpan.FromSeconds(7));

        Logged("front trace after the change: 0 ms 'Hades2'").ShouldBeTrue();
    }
}

using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>D-OVERLAY-ADMIN-FLUIDEZ (section 8 of ADR 0017): over a game that runs as administrator, one run of
/// the task freezes it and brings the overlay forward, and the window only comes in when it answered.</summary>
public sealed class OverlayOneRunTests : OverlayHostTest
{
    private void OpenOverAdministrator()
    {
        Env.FocusElevated(Game);
        Host.Open();
    }

    [Fact]
    public void Abre_escondida_e_so_aparece_depois_da_resposta_sem_segundo_pedido()
    {
        Start();
        var hold = Services.AdminTask.Hold = new TaskCompletionSource();

        OpenOverAdministrator();
        Journal.ShouldContain("surface:open:hidden");
        Journal.ShouldNotContain("surface:reveal");

        // What the task does when it succeeds: the overlay is the window in front.
        Desktop.Foreground = FakeOverlayDesktop.OverlayHandle;
        hold.SetResult();
        SpinWait.SpinUntil(() => Journal.Contains("surface:reveal"), TimeSpan.FromSeconds(2)).ShouldBeTrue();
        Clock.Advance(TimeSpan.FromMilliseconds(300));

        Journal.ShouldContain("task:SuspendAndFocus:200:777");
        Journal.ShouldNotContain("task:Focus:777");
        Journal.ShouldNotContain("task:Suspend:200");
    }

    [Fact]
    public void Sem_resposta_aparece_aos_1_5_s_com_aviso()
    {
        Start();
        Services.AdminTask.Hold = new TaskCompletionSource();

        OpenOverAdministrator();
        Clock.Advance(TimeSpan.FromMilliseconds(1499));
        Journal.ShouldNotContain("surface:reveal");
        Clock.Advance(TimeSpan.FromMilliseconds(1));

        Journal.ShouldContain("surface:reveal");
        Surface.View!.Note.ShouldBe("Overlay.Note.NotPausedSlow");
    }

    [Fact]
    public void Jogo_congelado_sem_a_frente_pede_a_frente_a_parte()
    {
        Start();
        Services.AdminTask.OneRunAnswer = ElevatedCloseReason.FrozenNotInFront;

        OpenOverAdministrator();

        Services.Pause.IsPaused.ShouldBeTrue();
        Journal.ShouldContain("task:Focus:777");
        Journal.ShouldNotContain("task:Suspend:200");
    }

    [Fact]
    public void Auxiliar_antigo_pausa_e_pede_a_frente_em_duas_vezes()
    {
        Start();
        Services.AdminTask.OneRunAnswer = ElevatedCloseReason.BadArguments;

        OpenOverAdministrator();

        Services.Pause.IsPaused.ShouldBeTrue();
        Journal.IndexOf("task:Suspend:200").ShouldBeLessThan(Journal.IndexOf("task:Focus:777"));
        Journal.ShouldContain("surface:reveal");
    }

    [Fact]
    public void Fechar_antes_da_resposta_retoma_o_jogo_e_nao_revela()
    {
        Start();
        var hold = Services.AdminTask.Hold = new TaskCompletionSource();
        OpenOverAdministrator();

        Host.Close();
        hold.SetResult();

        SpinWait.SpinUntil(() => Journal.Contains("task:Resume:200"), TimeSpan.FromSeconds(2)).ShouldBeTrue();
        Journal.ShouldNotContain("surface:reveal");
        Journal.ShouldContain("surface:close");
    }

    [Fact]
    public void Jogo_comum_abre_como_antes()
    {
        Start();

        Host.Open();

        Journal.ShouldBe(["read:game-front", "unlock-key", "freeze:200", "picture", "surface:open:focus", "focus:overlay"]);
    }

    [Fact]
    public void Buttons_pressed_before_the_window_shows_are_not_choices()
    {
        Start();
        var hold = Services.AdminTask.Hold = new TaskCompletionSource();
        OpenOverAdministrator();

        Press(GamepadButtons.B);
        Press(GamepadButtons.RightShoulder);
        Services.Gamepad.Held = GamepadButtons.B;
        Step();

        Host.IsOpen.ShouldBeTrue();
        hold.SetResult();
        Journal.ShouldContain("surface:reveal");

        // B is still down from before: it only counts after it is let go and pressed again.
        // The window is what tells: an overlay waiting for B to be let go so that it can finish closing is still "open".
        Step();
        Step();
        Journal.ShouldNotContain("surface:close");
        Surface.Model!.Screen.ShouldBe(OverlayScreen.Home);

        Services.Gamepad.Held = GamepadButtons.None;
        Step();
        Step();
        Press(GamepadButtons.B);
        Host.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void An_answer_after_the_window_showed_takes_the_note_away_and_does_not_ask_for_the_front_again()
    {
        Start();
        var hold = Services.AdminTask.Hold = new TaskCompletionSource();
        OpenOverAdministrator();
        Clock.Advance(TimeSpan.FromMilliseconds(1500));
        Surface.View!.Note.ShouldBe("Overlay.Note.NotPausedSlow");

        hold.SetResult();

        Surface.View!.Note.ShouldBeNull();
        Surface.View.GameFrozen.ShouldBeTrue();
        Journal.ShouldNotContain("task:Focus:777");
    }
}

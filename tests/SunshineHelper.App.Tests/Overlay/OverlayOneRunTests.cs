using Shouldly;
using SunshineHelper.Application.CloseGame;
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
        Start(freezeFirst: true, oneRun: true);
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
        Start(freezeFirst: true, oneRun: true);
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
        Start(freezeFirst: true, oneRun: true);
        Services.AdminTask.OneRunAnswer = ElevatedCloseReason.FrozenNotInFront;

        OpenOverAdministrator();

        Services.Pause.IsPaused.ShouldBeTrue();
        Journal.ShouldContain("task:Focus:777");
        Journal.ShouldNotContain("task:Suspend:200");
    }

    [Fact]
    public void Auxiliar_antigo_pausa_e_pede_a_frente_em_duas_vezes()
    {
        Start(freezeFirst: true, oneRun: true);
        Services.AdminTask.OneRunAnswer = ElevatedCloseReason.BadArguments;

        OpenOverAdministrator();

        Services.Pause.IsPaused.ShouldBeTrue();
        Journal.IndexOf("task:Suspend:200").ShouldBeLessThan(Journal.IndexOf("task:Focus:777"));
        Journal.ShouldContain("surface:reveal");
    }

    [Fact]
    public void Fechar_antes_da_resposta_retoma_o_jogo_e_nao_revela()
    {
        Start(freezeFirst: true, oneRun: true);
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
        Start(freezeFirst: true, oneRun: true);

        Host.Open();

        Journal.ShouldBe(["read:game-front", "freeze:200", "surface:open:focus", "focus:overlay"]);
    }

    [Fact]
    public void Desligado_faz_as_duas_chamadas_como_hoje()
    {
        Start(freezeFirst: true);

        OpenOverAdministrator();

        Journal.ShouldBe(["read:game-front", "task:Suspend:200", "surface:open:focus", "read:game-front", "task:Focus:777"]);
    }
}

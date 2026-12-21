using Shouldly;
using SunshineHelper.Application.Pause;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>Q2b: with <c>overlay.freezeFirst</c> on, the game is frozen before the overlay is shown
/// (ADR 0029). Off, the order is the one of today (the other test classes of this folder).</summary>
public sealed class OverlayFreezeFirstTests : OverlayHostTest
{
    [Fact]
    public void Ligada_congela_antes_de_abrir_a_janela()
    {
        Start(freezeFirst: true);

        Host.Open();

        Journal.ShouldBe(["read:game-front", "freeze:200", "surface:open:focus", "focus:overlay"]);
        Host.IsOpen.ShouldBeTrue();
    }

    [Fact]
    public void Ligada_pausa_mesmo_com_a_opcao_de_pausar_desligada()
    {
        Start(pauseGame: false, freezeFirst: true);

        Host.Open();

        Journal.ShouldBe(["read:game-front", "freeze:200", "surface:open:focus", "focus:overlay"]);
    }

    [Fact]
    public void Desligada_com_a_opcao_desligada_nao_pausa_como_hoje()
    {
        Start(pauseGame: false, freezeFirst: false);

        Host.Open();

        Journal.ShouldNotContain("freeze:200");
    }

    [Fact]
    public void Desligada_abre_sem_esperar_a_pausa_mesmo_com_ela_lenta()
    {
        Start(freezeFirst: false);
        Services.PausedStore.Hold = new TaskCompletionSource();

        Host.Open();

        Journal.ShouldBe(["read:game-front", "surface:open:focus", "focus:overlay"]);
    }

    [Fact]
    public void Pausa_direta_lenta_abre_aos_300_ms_com_aviso()
    {
        Start(freezeFirst: true);
        Services.PausedStore.Hold = new TaskCompletionSource();

        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(299));
        Journal.ShouldBe(["read:game-front"]);
        Host.IsOpen.ShouldBeTrue();

        Clock.Advance(TimeSpan.FromMilliseconds(1));

        Journal.ShouldBe(["read:game-front", "surface:open:focus", "focus:overlay"]);
        Surface.View!.Note.ShouldBe("Overlay.Note.NotPausedSlow");
    }

    [Fact]
    public void Pausa_que_termina_depois_do_limite_continua_valendo_e_tira_o_aviso()
    {
        Start(freezeFirst: true);
        var hold = Services.PausedStore.Hold = new TaskCompletionSource();
        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(300));

        hold.SetResult();
        Step();

        Journal.ShouldContain("freeze:200");
        Services.Pause.IsPaused.ShouldBeTrue();
        Surface.View!.Note.ShouldBeNull();
        Clock.Advance(TimeSpan.FromMilliseconds(300));
        Logged("freeze-before-show=timeout").ShouldBeTrue();
        Logged("pause=Paused").ShouldBeTrue();
    }

    [Fact]
    public void Pela_tarefa_elevada_o_limite_e_de_1_5_s()
    {
        Start(freezeFirst: true);
        Env.FocusElevated(Game);
        Services.AdminTask.Hold = new TaskCompletionSource();

        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(1499));
        Journal.ShouldNotContain("surface:open:focus");

        Clock.Advance(TimeSpan.FromMilliseconds(1));

        Journal.ShouldContain("surface:open:focus");
        Journal.IndexOf("task:Suspend:200").ShouldBeLessThan(Journal.IndexOf("surface:open:focus"));
        Surface.View!.Note.ShouldBe("Overlay.Note.NotPausedSlow");
    }

    [Fact]
    public void Pela_tarefa_elevada_rapida_abre_sem_aviso()
    {
        Start(freezeFirst: true);
        Env.FocusElevated(Game);

        Host.Open();

        // D-OVERLAY-ABRIR-ADMIN: over a game that runs as administrator the app's own request always
        // fails (UIPI), so the front is asked from the task at once, without the ~400 ms of tries.
        Journal.ShouldBe(["read:game-front", "task:Suspend:200", "surface:open:focus", "read:game-front", "task:Focus:777"]);
        Surface.View!.Note.ShouldBeNull();
    }

    [Fact]
    public void Falha_da_pausa_abre_o_overlay_na_hora_com_aviso()
    {
        Start(freezeFirst: true);
        Services.Pauser.FreezeResult = ProcessPauseResult.Failed;

        Host.Open();

        Journal.ShouldBe(["read:game-front", "freeze:200", "surface:open:focus", "focus:overlay"]);
        Surface.View!.Note.ShouldBe("Overlay.Note.NotPausedFailed");
        Clock.Advance(TimeSpan.FromMilliseconds(300));
        Logged("freeze-before-show=failed").ShouldBeTrue();
    }

    [Fact]
    public void Jogo_protegido_abre_sem_aviso()
    {
        Start(freezeFirst: true);
        Env.Focus(Other);
        Desktop.ForegroundProcessId = Other.Id;

        Host.Open();

        Surface.View!.Note.ShouldBeNull();
        Services.Pause.IsPaused.ShouldBeFalse();
        Clock.Advance(TimeSpan.FromMilliseconds(300));
        Logged("freeze-before-show=skipped").ShouldBeTrue();
    }

    [Fact]
    public void Relatorio_de_abertura_traz_freeze_ms_e_freeze_before_show()
    {
        Start(freezeFirst: true);

        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(300));

        Logged("freeze-ms=").ShouldBeTrue();
        Logged("freeze-before-show=yes").ShouldBeTrue();
    }

    [Fact]
    public void Freeze_ms_do_relatorio_vem_do_relogio_do_overlay()
    {
        Start(freezeFirst: true);
        var hold = Services.PausedStore.Hold = new TaskCompletionSource();

        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(300));
        hold.SetResult();
        Step();
        Clock.Advance(TimeSpan.FromMilliseconds(300));

        Logged("freeze-ms=300;").ShouldBeTrue();
    }

    [Fact]
    public void Desligada_o_relatorio_nao_ganha_campos_novos()
    {
        Start();

        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(300));

        Logged("open report:").ShouldBeTrue();
        Logged("freeze-ms=").ShouldBeFalse();
        Logged("freeze-before-show").ShouldBeFalse();
    }

    [Fact]
    [Trait("Category", "Quarantine")]
    [Trait("Problem", "CI-OVERLAY-FREEZEFIRST-INSTAVEL")]
    public void Fechar_durante_a_espera_nao_deixa_o_jogo_congelado_nem_abre_a_janela()
    {
        Start(freezeFirst: true);
        var hold = Services.PausedStore.Hold = new TaskCompletionSource();
        Host.Open();

        Host.Close();
        hold.SetResult();

        Resumed().ShouldBeTrue();
        Journal.ShouldBe(["read:game-front", "freeze:200", "unfreeze:200"]);
        Host.IsOpen.ShouldBeFalse();
    }

    [Fact]
    [Trait("Category", "Quarantine")]
    [Trait("Problem", "CI-OVERLAY-FREEZEFIRST-INSTAVEL")]
    public void Fechar_depois_do_limite_e_antes_da_pausa_terminar_retoma_o_jogo()
    {
        Start(freezeFirst: true);
        var hold = Services.PausedStore.Hold = new TaskCompletionSource();
        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(300));
        Host.Close();
        Clock.Advance(TimeSpan.FromSeconds(1));

        hold.SetResult();
        Clock.Advance(TimeSpan.FromSeconds(1));

        Resumed().ShouldBeTrue();
        Journal.ShouldContain("unfreeze:200");
    }

    /// <summary>The service hands its lock to the next waiter on another thread, so the resume that
    /// follows a late pause ends a moment after the call that released it.</summary>
    private bool Resumed() => SpinWait.SpinUntil(() => !Services.Pause.IsPaused && Journal.Contains("unfreeze:200"), TimeSpan.FromSeconds(2));
}

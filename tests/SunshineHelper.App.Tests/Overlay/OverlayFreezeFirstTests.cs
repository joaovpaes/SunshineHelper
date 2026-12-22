using Shouldly;
using SunshineHelper.Application.Pause;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>Q2b: the game is frozen before the overlay is shown (ADR 0029).</summary>
public sealed class OverlayFreezeFirstTests : OverlayHostTest
{
    [Fact]
    public void Congela_antes_de_abrir_a_janela()
    {
        Start();

        Host.Open();

        Journal.ShouldBe(["read:game-front", "unlock-key", "freeze:200", "picture", "surface:open:focus", "focus:overlay"]);
        Host.IsOpen.ShouldBeTrue();
    }

    [Fact]
    public void Pausa_direta_lenta_abre_aos_300_ms_com_aviso()
    {
        Start();
        Services.PausedStore.Hold = new TaskCompletionSource();

        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(299));
        Journal.ShouldBe(["read:game-front", "unlock-key"]);
        Host.IsOpen.ShouldBeTrue();

        Clock.Advance(TimeSpan.FromMilliseconds(1));

        Journal.ShouldBe(["read:game-front", "unlock-key", "surface:open:focus", "focus:overlay"]);
        Surface.View!.Note.ShouldBe("Overlay.Note.NotPausedSlow");
    }

    [Fact]
    public void Pausa_que_termina_depois_do_limite_continua_valendo_e_tira_o_aviso()
    {
        Start();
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
    public void Falha_da_pausa_abre_o_overlay_na_hora_com_aviso()
    {
        Start();
        Services.Pauser.FreezeResult = ProcessPauseResult.Failed;

        Host.Open();

        Journal.ShouldBe(["read:game-front", "unlock-key", "freeze:200", "surface:open:focus", "focus:overlay"]);
        Surface.View!.Note.ShouldBe("Overlay.Note.NotPausedFailed");
        Clock.Advance(TimeSpan.FromMilliseconds(300));
        Logged("freeze-before-show=failed").ShouldBeTrue();
    }

    [Fact]
    public void Jogo_protegido_abre_sem_aviso()
    {
        Start();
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
        Start();

        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(300));

        Logged("freeze-ms=").ShouldBeTrue();
        Logged("freeze-before-show=yes").ShouldBeTrue();
    }

    [Fact]
    public void Freeze_ms_do_relatorio_vem_do_relogio_do_overlay()
    {
        Start();
        var hold = Services.PausedStore.Hold = new TaskCompletionSource();

        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(300));
        hold.SetResult();
        Step();
        Clock.Advance(TimeSpan.FromMilliseconds(300));

        Logged("freeze-ms=300;").ShouldBeTrue();
    }

    [Fact]
    [Trait("Category", "Quarantine")]
    [Trait("Problem", "CI-OVERLAY-FREEZEFIRST-INSTAVEL")]
    public void Fechar_durante_a_espera_nao_deixa_o_jogo_congelado_nem_abre_a_janela()
    {
        Start();
        var hold = Services.PausedStore.Hold = new TaskCompletionSource();
        Host.Open();

        Host.Close();
        hold.SetResult();

        Resumed().ShouldBeTrue();
        Journal.ShouldBe(["read:game-front", "unlock-key", "freeze:200", "unfreeze:200"]);
        Host.IsOpen.ShouldBeFalse();
    }

    [Fact]
    [Trait("Category", "Quarantine")]
    [Trait("Problem", "CI-OVERLAY-FREEZEFIRST-INSTAVEL")]
    public void Fechar_depois_do_limite_e_antes_da_pausa_terminar_retoma_o_jogo()
    {
        Start();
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

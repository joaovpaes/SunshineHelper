using Shouldly;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>D-OVERLAY-PRIMEIRA-ABERTURA: the window is shown once outside the
/// screen when the stream starts, without the focus and without touching the game.</summary>
public sealed class OverlayWarmUpTests : OverlayHostTest
{
    private static readonly TimeSpan _enough = TimeSpan.FromMilliseconds(100);

    [Fact]
    public void Mostra_fora_da_tela_e_fecha_sem_foco_nem_pausa()
    {
        Start();

        Task warmUp = Host.WarmUpAsync();
        Journal.ShouldBe(["surface:open:offscreen"]);
        Host.IsOpen.ShouldBeFalse();
        Clock.Advance(_enough);

        warmUp.IsCompletedSuccessfully.ShouldBeTrue();
        Journal.ShouldBe(["surface:open:offscreen", "surface:close"]);
        Logged("window shown once outside the screen").ShouldBeTrue();
    }


    [Fact]
    public void So_na_primeira_transmissao_do_app()
    {
        Start();
        _ = Host.WarmUpAsync();
        Clock.Advance(_enough);
        Journal.Clear();

        _ = Host.WarmUpAsync();

        Journal.ShouldBeEmpty();
    }

    [Fact]
    public void Com_o_overlay_aberto_nao_faz_nada()
    {
        Start();
        Host.Open();
        Journal.Clear();

        _ = Host.WarmUpAsync();

        Journal.ShouldBeEmpty();
    }

    [Fact]
    public void Abrir_no_meio_do_preparo_abre_normalmente_e_so_o_preparo_fecha()
    {
        Start();
        _ = Host.WarmUpAsync();

        Host.Open();
        Clock.Advance(_enough);

        Journal.ShouldContain("surface:open:focus");
        Journal.Count(line => line == "surface:close").ShouldBe(1);
        Host.IsOpen.ShouldBeTrue();
    }

    [Fact]
    public void The_window_outside_the_screen_is_drawn_once_with_the_empty_menu()
    {
        Start();

        _ = Host.WarmUpAsync();

        Surface.View!.StatusText.ShouldBe("Overlay.Status.Streaming");
        Surface.View.Note.ShouldBeNull();
        Surface.Model.ShouldNotBeNull();
    }

    [Fact]
    public void After_an_opening_there_is_nothing_left_to_prepare()
    {
        Start();
        Host.Open();
        Step();
        Host.Close();
        Host.IsOpen.ShouldBeFalse();
        Journal.Clear();

        _ = Host.WarmUpAsync();

        Journal.ShouldBeEmpty();
    }

    [Fact]
    public void While_the_game_is_being_frozen_there_is_no_window_to_prepare()
    {
        Start();
        Services.PausedStore.Hold = new TaskCompletionSource();
        Host.Open();
        Journal.Clear();

        _ = Host.WarmUpAsync();

        Journal.ShouldBeEmpty();
    }
}

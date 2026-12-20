using Shouldly;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>D-OVERLAY-PRIMEIRA-ABERTURA: with <c>overlay.warmUpWindow</c> on, the window is shown once outside the
/// screen when the stream starts, without the focus and without touching the game.</summary>
public sealed class OverlayWarmUpTests : OverlayHostTest
{
    private static readonly TimeSpan _enough = TimeSpan.FromMilliseconds(100);

    [Fact]
    public void Ligada_mostra_fora_da_tela_e_fecha_sem_foco_nem_pausa()
    {
        Start(freezeFirst: true, warmUpWindow: true);

        Task warmUp = Host.WarmUpAsync();
        Journal.ShouldBe(["surface:open:offscreen"]);
        Host.IsOpen.ShouldBeFalse();
        Clock.Advance(_enough);

        warmUp.IsCompletedSuccessfully.ShouldBeTrue();
        Journal.ShouldBe(["surface:open:offscreen", "surface:close"]);
        Logged("window shown once outside the screen").ShouldBeTrue();
    }

    [Fact]
    public void Desligada_nao_faz_nada()
    {
        Start(freezeFirst: true);

        Host.WarmUpAsync().IsCompletedSuccessfully.ShouldBeTrue();

        Journal.ShouldBeEmpty();
    }

    [Fact]
    public void So_na_primeira_transmissao_do_app()
    {
        Start(warmUpWindow: true);
        _ = Host.WarmUpAsync();
        Clock.Advance(_enough);
        Journal.Clear();

        _ = Host.WarmUpAsync();

        Journal.ShouldBeEmpty();
    }

    [Fact]
    public void Com_o_overlay_aberto_nao_faz_nada()
    {
        Start(warmUpWindow: true);
        Host.Open();
        Journal.Clear();

        _ = Host.WarmUpAsync();

        Journal.ShouldBeEmpty();
    }

    [Fact]
    public void Abrir_no_meio_do_preparo_abre_normalmente_e_so_o_preparo_fecha()
    {
        Start(freezeFirst: true, warmUpWindow: true);
        _ = Host.WarmUpAsync();

        Host.Open();
        Clock.Advance(_enough);

        Journal.ShouldContain("surface:open:focus");
        Journal.Count(line => line == "surface:close").ShouldBe(1);
        Host.IsOpen.ShouldBeTrue();
    }
}

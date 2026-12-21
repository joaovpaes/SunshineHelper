using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using Xunit;

namespace SunshineHelper.Application.Tests.Overlay;

/// <summary>EV6: the overlay's frames over 100 ms by screen, with the changes of screen apart, told in one line when it
/// closes; the tablet test sums them (tools/tablet_results.ps1).</summary>
public class OverlayFrameTallyTests
{
    private static TimeSpan Ms(double ms) => TimeSpan.FromMilliseconds(ms);

    [Fact]
    public void Sem_quadros_nao_ha_linha()
    {
        var tally = new OverlayFrameTally();
        tally.Tick(Ms(0), OverlayScreen.Home);

        tally.Describe().ShouldBeNull();
    }

    [Fact]
    public void Conta_os_quadros_de_cada_tela_e_os_acima_de_100_ms()
    {
        var tally = new OverlayFrameTally();
        foreach (double t in new double[] { 0, 16, 32, 150, 166 })
        {
            tally.Tick(Ms(t), OverlayScreen.Home);
        }

        tally.Describe().ShouldBe("frames by screen (frames, over 100 ms, longest ms): Home 4 1 118");
    }

    [Fact]
    public void A_espera_logo_depois_da_troca_de_tela_conta_a_parte()
    {
        // The screen changed during the tick at 32 ms: the wait until the next one (its drawing) is the change's.
        var tally = new OverlayFrameTally();
        tally.Tick(Ms(0), OverlayScreen.Home);
        tally.Tick(Ms(16), OverlayScreen.Home);
        tally.Tick(Ms(32), OverlayScreen.Home);
        tally.Tick(Ms(232), OverlayScreen.Adjust);
        tally.Tick(Ms(248), OverlayScreen.Adjust);
        tally.Tick(Ms(368), OverlayScreen.Adjust);

        tally.Describe().ShouldBe("frames by screen (frames, over 100 ms, longest ms): Home 2 0 16; Adjust 2 1 120; screen changes 1 1 200");
    }

    [Fact]
    public void A_espera_durante_a_troca_de_resolucao_ou_HDR_conta_a_parte()
    {
        // PV3: Windows stalls every window while it switches the screen mode; the waits that begin or end while a change
        // is under way are the change's, not the screen's.
        var tally = new OverlayFrameTally();
        tally.Tick(Ms(0), OverlayScreen.Adjust);
        tally.Tick(Ms(16), OverlayScreen.Adjust, changing: true);
        tally.Tick(Ms(32), OverlayScreen.Adjust, changing: true);
        tally.Tick(Ms(450), OverlayScreen.Adjust);
        tally.Tick(Ms(466), OverlayScreen.Adjust);

        tally.Describe().ShouldBe("frames by screen (frames, over 100 ms, longest ms): Adjust 1 0 16; display changes 3 1 418");
    }

    [Fact]
    public void Troca_de_tela_durante_a_troca_de_resolucao_conta_na_troca_de_resolucao()
    {
        var tally = new OverlayFrameTally();
        tally.Tick(Ms(0), OverlayScreen.Profiles, changing: true);
        tally.Tick(Ms(900), OverlayScreen.Home, changing: true);

        tally.Describe().ShouldBe("frames by screen (frames, over 100 ms, longest ms): display changes 1 1 900");
    }

    [Fact]
    public void Exatamente_100_ms_nao_conta_como_lento()
    {
        var tally = new OverlayFrameTally();
        tally.Tick(Ms(0), OverlayScreen.Profiles);
        tally.Tick(Ms(100), OverlayScreen.Profiles);

        tally.Describe().ShouldBe("frames by screen (frames, over 100 ms, longest ms): Profiles 1 0 100");
    }

    [Fact]
    public void Recomecar_esquece_a_abertura_anterior()
    {
        var tally = new OverlayFrameTally();
        tally.Tick(Ms(0), OverlayScreen.Home);
        tally.Tick(Ms(500), OverlayScreen.Home);

        tally.Restart();
        tally.Tick(Ms(10_000), OverlayScreen.Windows);
        tally.Tick(Ms(10_016), OverlayScreen.Windows);

        tally.Describe().ShouldBe("frames by screen (frames, over 100 ms, longest ms): Windows 1 0 16");
    }
}

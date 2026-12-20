using Shouldly;
using SunshineHelper.Application.Overlay;
using Xunit;

namespace SunshineHelper.Application.Tests.Overlay;

/// <summary>D-OVERLAY-FLUIDEZ-60FPS and D-OVERLAY-PAUSA-QUADROS: the count of frames drawn while the overlay slides,
/// and when the slow ones came, told in the log.</summary>
public class FrameCadenceTests
{
    private static TimeSpan Ms(double ms) => TimeSpan.FromMilliseconds(ms);

    [Fact]
    public void Quadros_regulares_a_60_por_segundo_dao_60_e_o_maior_intervalo_de_17_ms()
    {
        var cadence = new FrameCadence();
        for (int i = 0; i <= 36; i++)
        {
            cadence.Tick(Ms(1000.0 / 60 * i));
        }

        var result = cadence.Result;
        result.Frames.ShouldBe(37);
        result.PerSecond.ShouldBeInRange(59, 61);
        result.LongestGapMs.ShouldBe(17);
    }

    [Fact]
    public void O_mesmo_instante_repetido_conta_um_quadro_so()
    {
        var cadence = new FrameCadence();
        cadence.Tick(Ms(0));
        cadence.Tick(Ms(16));
        cadence.Tick(Ms(16));
        cadence.Tick(Ms(32));

        cadence.Result.Frames.ShouldBe(3);
    }

    [Fact]
    public void Um_quadro_lento_aparece_como_o_maior_intervalo()
    {
        var cadence = new FrameCadence();
        foreach (double t in new[] { 0, 16, 32, 250, 266 })
        {
            cadence.Tick(Ms(t));
        }

        cadence.Result.LongestGapMs.ShouldBe(218);
        cadence.Result.Frames.ShouldBe(5);
    }

    [Fact]
    public void Sem_quadros_nao_divide_por_zero()
    {
        var result = new FrameCadence().Result;

        result.Frames.ShouldBe(0);
        result.PerSecond.ShouldBe(0);
        result.LongestGapMs.ShouldBe(0);
    }

    [Fact]
    public void A_linha_diz_o_que_foi_medido_os_quadros_e_a_taxa_pedida()
    {
        var cadence = new FrameCadence();
        for (int i = 0; i <= 10; i++)
        {
            cadence.Tick(Ms(10.0 * i));
        }

        string line = cadence.Describe("slide in", 120);

        line.ShouldBe("slide in: 11 frames in 100 ms (100 per second), longest gap 10 ms; asked for 120 per second; median gap 10 ms; 0 slow over 13 ms");
    }

    [Fact]
    public void Um_tranco_so_aparece_com_o_momento_em_que_comecou()
    {
        // D-OVERLAY-PAUSA-QUADROS: one stall (the app busy) and an even slowness (the screen) look alike in the rate.
        var cadence = new FrameCadence();
        foreach (double t in new double[] { 0, 8, 16, 66, 74, 82 })
        {
            cadence.Tick(Ms(t));
        }

        string line = cadence.Describe("slide in", 120);

        line.ShouldEndWith("; median gap 8 ms; 1 slow over 13 ms; worst at 16 ms (50)");
    }

    [Fact]
    public void Lento_por_igual_mostra_a_mediana_alta_e_os_tres_piores()
    {
        var cadence = new FrameCadence();
        foreach (double t in new double[] { 0, 15, 30, 50, 65, 80 })
        {
            cadence.Tick(Ms(t));
        }

        string line = cadence.Describe("slide in", 120);

        line.ShouldEndWith("; median gap 15 ms; 5 slow over 13 ms; worst at 30 ms (20), 0 ms (15), 15 ms (15)");
    }
}

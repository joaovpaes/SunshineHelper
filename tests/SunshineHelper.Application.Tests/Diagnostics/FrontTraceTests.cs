using Shouldly;
using SunshineHelper.Application.Diagnostics;
using Xunit;

namespace SunshineHelper.Application.Tests.Diagnostics;

public sealed class FrontTraceTests
{
    [Fact]
    public void Guarda_so_as_mudancas_com_o_instante()
    {
        var trace = new FrontTrace();

        trace.Add(TimeSpan.Zero, "Charlie");
        trace.Add(TimeSpan.FromMilliseconds(100), "Charlie");
        trace.Add(TimeSpan.FromMilliseconds(200), "Playnite.FullscreenApp");
        trace.Add(TimeSpan.FromMilliseconds(300), "Charlie");

        trace.Describe().ShouldBe("0 ms 'Charlie'; 200 ms 'Playnite.FullscreenApp'; 300 ms 'Charlie'");
    }

    [Fact]
    public void Sem_amostra_diz_que_nao_ha_nada()
    {
        new FrontTrace().Describe().ShouldBe("-");
    }

    [Fact]
    public void Limita_o_numero_de_mudancas_e_conta_o_resto()
    {
        var trace = new FrontTrace();

        for (int i = 0; i < FrontTrace.MaxChanges + 3; i++)
        {
            trace.Add(TimeSpan.FromMilliseconds(i * 100), i % 2 == 0 ? "a" : "b");
        }

        trace.Describe().ShouldEndWith("; +3 more");
    }
}

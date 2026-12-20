using SunshineHelper.Application.Overlay;
using Xunit;

namespace SunshineHelper.Application.Tests.Overlay;

/// <summary>D-OVERLAY-PRIMEIRA-ABERTURA: how long each step of an opening took.</summary>
public class StepTimesTests
{
    [Fact]
    public void Cada_passo_conta_so_o_tempo_desde_o_anterior()
    {
        var now = TimeSpan.FromSeconds(5);
        var steps = new StepTimes(() => now);

        now += TimeSpan.FromMilliseconds(12);
        steps.Mark("show");
        now += TimeSpan.FromMilliseconds(640);
        steps.Mark("focus");

        Assert.Equal("open steps: show-ms=12; focus-ms=640", steps.Describe("open steps"));
    }

    [Fact]
    public void Sem_passo_nenhum_a_linha_diz_isso() =>
        Assert.Equal("open steps: none", new StepTimes(() => TimeSpan.Zero).Describe("open steps"));
}

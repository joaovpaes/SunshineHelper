using Shouldly;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>D-OVERLAY-PRIMEIRA-ABERTURA: each opening writes how long every step took, so a slow one
/// tells which step it was. It only observes: the order of the calls is the one of the other classes.</summary>
public sealed class OverlayOpenStepsTests : OverlayHostTest
{
    [Fact]
    public void A_demora_do_foco_aparece_no_passo_do_foco()
    {
        Start(freezeFirst: true);
        Desktop.OnFocus = () => Clock.Advance(TimeSpan.FromMilliseconds(640));

        Host.Open();

        Logged("open steps: prepare-ms=0; unlock-ms=0; freeze-ms=0; picture-ms=0; create-ms=0; show-ms=0; focus-ms=640; draw-ms=0").ShouldBeTrue();
    }

    [Fact]
    public void A_espera_da_pausa_aparece_no_passo_da_pausa()
    {
        Start(freezeFirst: true);
        Services.PausedStore.Hold = new TaskCompletionSource();

        Host.Open();
        Clock.Advance(TimeSpan.FromMilliseconds(300));

        Logged("open steps: prepare-ms=0; unlock-ms=0; freeze-ms=300; create-ms=0;").ShouldBeTrue();
    }

    [Fact]
    public void Sem_congelar_antes_a_linha_nao_tem_o_passo_da_pausa()
    {
        Start(freezeFirst: false);

        Host.Open();

        Logged("open steps: prepare-ms=0; create-ms=0; show-ms=0; focus-ms=0; draw-ms=0").ShouldBeTrue();
    }
}

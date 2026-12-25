using Shouldly;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>CE5 (docs/adr/0070-modo-desktop-para-corrigir-erros.md): the person is fixing something in Windows, and no curtain covers
/// it. A game that starts is the end of the mode.</summary>
public sealed class CurtainDesktopTests : CurtainServiceTest
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Jogo_que_acaba_no_modo_desktop_nao_abre_a_cortina(bool desktop)
    {
        StreamingWithoutCurtain();
        _env.Focus(_game);
        if (desktop)
        {
            _live.DesktopOpened();
        }

        Notice("stopped");

        _service.IsActive.ShouldBe(!desktop);
    }

    [Fact]
    public void Jogo_que_comeca_encerra_o_modo_desktop_e_abre_a_cortina()
    {
        StreamingWithoutCurtain();
        _live.DesktopOpened();

        Notice("starting");

        _live.Current.Desktop.ShouldBeFalse();
        _service.IsActive.ShouldBeTrue();
    }
}

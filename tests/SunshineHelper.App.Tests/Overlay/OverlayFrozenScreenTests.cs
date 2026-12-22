using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>D-OVERLAY-RESOLUCAO-CONGELADO: after the screen changes resolution with the game frozen,
/// the overlay covers what is behind it.</summary>
public sealed class OverlayFrozenScreenTests : OverlayHostTest
{
    private void ChangeSomething(Resolution? screenAfter)
    {
        Services.OnChange = () => Desktop.Screen = screenAfter ?? Desktop.Screen;
        GoTo(OverlayScreen.Adjust);
        Press(GamepadButtons.DPadRight);
        Journal.Clear();
        Press(GamepadButtons.A);
        Journal.ShouldContain(line => line.StartsWith("app:change:", StringComparison.Ordinal));
    }

    [Fact]
    public void Tela_nova_com_o_jogo_congelado_cobre_o_fundo()
    {
        OpenReady();

        ChangeSomething(new Resolution(1920, 1080));

        Journal.ShouldContain("surface:cover");
    }

    [Fact]
    public void Tela_que_ficou_igual_nao_cobre_o_fundo()
    {
        // The driver refused the resolution, or only HDR or FPS changed.
        OpenReady();

        ChangeSomething(screenAfter: null);

        Journal.ShouldNotContain("surface:cover");
    }

    [Fact]
    public void Jogo_que_nao_foi_congelado_nao_cobre_o_fundo()
    {
        OpenReady(exceptGame: true);

        ChangeSomething(new Resolution(1920, 1080));

        Journal.ShouldNotContain("surface:cover");
    }
}

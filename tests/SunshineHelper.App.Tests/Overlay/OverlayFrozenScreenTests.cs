using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>D-OVERLAY-RESOLUCAO-CONGELADO: after a change of resolution with the game frozen, the
/// overlay covers what is behind it.</summary>
public sealed class OverlayFrozenScreenTests : OverlayHostTest
{
    private void ChangeResolution()
    {
        GoTo(OverlayScreen.Adjust);
        Press(GamepadButtons.DPadRight);
        Journal.Clear();
        Press(GamepadButtons.A);
    }

    [Fact]
    public void Resolucao_nova_com_o_jogo_congelado_cobre_o_fundo()
    {
        OpenReady();

        ChangeResolution();

        Journal.ShouldContain("surface:cover");
    }

    [Fact]
    public void Jogo_que_nao_foi_congelado_nao_cobre_o_fundo()
    {
        OpenReady(pauseGame: false);

        ChangeResolution();

        Journal.ShouldContain(line => line.StartsWith("app:change:", StringComparison.Ordinal));
        Journal.ShouldNotContain("surface:cover");
    }
}

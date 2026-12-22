using Shouldly;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>D-OVERLAY-PRIMEIRA-ABERTURA: the key that lets the app
/// take the front is sent while the game still answers, before it is frozen.</summary>
public sealed class OverlayUnlockBeforeFreezeTests : OverlayHostTest
{
    [Fact]
    public void Manda_a_tecla_antes_de_congelar()
    {
        Start(freezeFirst: true);

        Host.Open();

        Journal.ShouldBe(["read:game-front", "unlock-key", "freeze:200", "picture", "surface:open:focus", "focus:overlay"]);
    }


    [Fact]
    public void Sem_tirar_o_foco_do_jogo_nao_manda_a_tecla()
    {
        Start(takeFocus: false, freezeFirst: true);

        Host.Open();

        Journal.ShouldNotContain("unlock-key");
    }

    [Fact]
    public void Sobre_jogo_de_administrador_nao_manda_a_tecla()
    {
        // The front is asked from the administrator task there; the key would not help.
        Start(freezeFirst: true);
        Env.FocusElevated(Game);

        Host.Open();

        Journal.ShouldNotContain("unlock-key");
    }

    [Fact]
    public void O_tempo_da_tecla_tem_passo_proprio_no_log()
    {
        Start(freezeFirst: true);
        Desktop.OnUnlock = () => Clock.Advance(TimeSpan.FromMilliseconds(4));

        Host.Open();

        Logged("open steps: prepare-ms=0; unlock-ms=4; freeze-ms=0;").ShouldBeTrue();
    }
}

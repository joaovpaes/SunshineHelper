using Shouldly;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Protocol;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>D-OVERLAY-RESOLUCAO-CONGELADO: after the screen changes resolution with the game frozen,
/// the overlay covers what is behind it, by a change of settings or by "Restore now", and keeps the picture of the game when
/// it has one (FL2).</summary>
public sealed class OverlayFrozenScreenTests : OverlayHostTest
{
    private const string PictureStays = "the resolution changed with the game frozen: the picture of the game stays";
    private const string Black = "the resolution changed with the game frozen: covering what is behind the overlay";

    private void RestoreNow(Resolution? screenAfter, bool ok = true)
    {
        Services.RestoreAnswer = () =>
        {
            Desktop.Screen = screenAfter ?? Desktop.Screen;
            return new ChannelResponse { Ok = ok };
        };
        Choose(OverlayItem.Restore);
        Journal.Clear();
        Press(GamepadButtons.A);
        Logged("restore now: ").ShouldBeTrue();
    }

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

    [Fact]
    public void O_log_diz_que_a_imagem_do_jogo_continua()
    {
        OpenReady();

        ChangeSomething(new Resolution(1920, 1080));

        Logged(PictureStays).ShouldBeTrue();
        Logged(Black).ShouldBeFalse();
    }

    [Fact]
    public void Sem_a_foto_do_jogo_o_log_diz_que_o_fundo_foi_coberto()
    {
        Start();
        Desktop.PictureWorks = false;
        Host.Open();
        Step();

        ChangeSomething(new Resolution(1920, 1080));

        Logged(Black).ShouldBeTrue();
        Logged(PictureStays).ShouldBeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Restaurar_com_o_jogo_congelado_cobre_a_tela_que_mudou(bool ok)
    {
        // The game stays frozen after "Restore now". Judged by the screen: a restore that failed halfway may have changed it.
        OpenReady();

        RestoreNow(new Resolution(1920, 1080), ok);

        Journal.ShouldContain("surface:cover");
        Logged(PictureStays).ShouldBeTrue();
    }

    [Fact]
    public void Restaurar_sem_mudar_a_tela_nao_cobre_o_fundo()
    {
        OpenReady();

        RestoreNow(screenAfter: null);

        Journal.ShouldNotContain("surface:cover");
    }

    [Fact]
    public void Restaurar_com_o_jogo_rodando_nao_cobre_o_fundo()
    {
        OpenReady(exceptGame: true);

        RestoreNow(new Resolution(1920, 1080));

        Journal.ShouldNotContain("surface:cover");
    }
}

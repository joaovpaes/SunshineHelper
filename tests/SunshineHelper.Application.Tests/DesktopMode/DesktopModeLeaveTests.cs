using Shouldly;
using Xunit;

namespace SunshineHelper.Application.Tests.DesktopMode;

/// <summary>Every way out of the desktop mode (docs/adr/0070-modo-desktop-para-corrigir-erros.md).</summary>
public class DesktopModeLeaveTests : DesktopModeServiceTest
{
    [Fact]
    public async Task O_cartao_traz_o_Playnite_e_esconde_o_Windows_de_novo()
    {
        await EnterAsync();

        await _service.ReturnToPlayniteAsync(Token);

        _did.ShouldBe(["sem cartão", "Playnite ouve", "vez", "esconde barra", "esconde fundo"]);
        _env.Calls.ShouldContain("front:Playnite.FullscreenApp");
        _service.IsOn.ShouldBeFalse();
        _live.Current.Desktop.ShouldBeFalse();
    }

    [Fact]
    public async Task Pelo_overlay_quem_traz_o_Playnite_e_o_overlay()
    {
        await EnterAsync();

        await _service.LeaveAsync("the overlay goes back to Playnite", Token);

        _did.ShouldBe(["sem cartão", "vez", "esconde barra", "esconde fundo"]);
        _env.Calls.ShouldNotContain("front:Playnite.FullscreenApp");
    }

    [Fact]
    public async Task Um_jogo_que_comeca_a_abrir_encerra_o_modo_sozinho()
    {
        await EnterAsync();

        _live.GameStarting("Outro", "Steam", "", "");
        Look();

        _did.ShouldBe(["sem cartão", "vez", "esconde barra", "esconde fundo"]);
        _service.IsOn.ShouldBeFalse();
    }

    [Fact]
    public async Task O_fim_da_transmissao_tira_o_cartao()
    {
        await EnterAsync();

        _live.StreamEnded();
        Look();

        _did.ShouldContain("sem cartão");
        _service.IsOn.ShouldBeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task O_Playnite_ou_o_jogo_que_vem_a_frente_encerra_o_modo(bool playnite)
    {
        _live.GameOnScreen(_game, _game.Id * 10);
        await EnterAsync();
        _env.Focus(_store);
        Look();
        _service.IsOn.ShouldBeTrue();

        _env.Focus(playnite ? _playnite : _game);
        Look();

        _service.IsOn.ShouldBeFalse();
        _env.Calls.ShouldNotContain("front:Playnite.FullscreenApp");
    }

    // Right after minimizing, Windows can still answer with the window that was in front.
    [Fact]
    public async Task O_jogo_ainda_a_frente_logo_depois_de_entrar_nao_conta_como_volta()
    {
        _live.GameOnScreen(_game, _game.Id * 10);
        await EnterAsync();

        Look();

        _service.IsOn.ShouldBeTrue();
    }

    [Fact]
    public async Task Fora_do_modo_nada_e_lido_nem_escondido()
    {
        await EnterAsync();
        await _service.ReturnToPlayniteAsync(Token);
        _did.Clear();
        _env.Focus(_playnite);

        Look();
        await _service.LeaveAsync("again", Token);

        _did.ShouldBeEmpty();
    }

    private async Task EnterAsync()
    {
        await _service.EnterAsync(Token);
        _did.Clear();
        _env.Calls.Clear();
    }
}

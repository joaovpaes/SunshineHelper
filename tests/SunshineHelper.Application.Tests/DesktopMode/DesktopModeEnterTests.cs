using Shouldly;
using SunshineHelper.Application.DesktopMode;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Pause;
using Xunit;

namespace SunshineHelper.Application.Tests.DesktopMode;

/// <summary>Entering the desktop mode (docs/adr/0070-modo-desktop-para-corrigir-erros.md).</summary>
public class DesktopModeEnterTests : DesktopModeServiceTest
{
    [Fact]
    public async Task Tira_o_jogo_e_o_Playnite_da_frente_mostra_o_Windows_e_so_entao_o_cartao()
    {
        _live.GameOnScreen(_game, _game.Id * 10);

        (await _service.EnterAsync(Token)).ShouldBe(DesktopModeResult.Opened);

        _did.ShouldBe(["minimiza 200", "minimiza 100", "vez", "mostra barra", "mostra fundo", "cartão"]);
        _service.IsOn.ShouldBeTrue();
        _live.Current.Desktop.ShouldBeTrue();
    }

    [Fact]
    public async Task Jogo_pausado_roda_so_o_tempo_de_minimizar_e_continua_pausado()
    {
        (await _pause.PauseAsync(_env.Foreground, Token)).ShouldBe(PauseResult.Paused);
        _pauser.Calls.Clear();

        (await _service.EnterAsync(Token)).ShouldBe(DesktopModeResult.Opened);

        _did.ShouldContain("minimiza 200");
        _pauser.Calls.ShouldBe(["resume:200", "suspend:200"]);
        _pause.IsPausedGame(_game).ShouldBeTrue();
    }

    // A profile without the curtain, and a game on the exceptions of the pause: nobody watches it nor froze it.
    [Fact]
    public async Task Jogo_que_so_o_Playnite_conhece_tambem_sai_da_frente()
    {
        _fakes.Record(@"C:\Games\Delta");
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));

        await _service.EnterAsync(Token);

        _did.ShouldContain("minimiza 200");
    }

    [Fact]
    public async Task A_janela_com_o_erro_fica_onde_esta()
    {
        await _service.EnterAsync(Token);

        _windows.Windows.Single(w => w.Process == _store).Minimized.ShouldBeFalse();
    }

    [Fact]
    public async Task Jogo_que_nao_sai_da_frente_nao_deixa_o_modo_abrir()
    {
        _live.GameOnScreen(_game, _game.Id * 10);
        _minimizer.Refuses.Add(_game.Id * 10);

        (await _service.EnterAsync(Token)).ShouldBe(DesktopModeResult.GameStays);

        _did.ShouldBe(["minimiza 200"]);
        _service.IsOn.ShouldBeFalse();
        _live.Current.Desktop.ShouldBeFalse();
    }

    [Fact]
    public async Task Sem_transmissao_nada_acontece()
    {
        _live.StreamEnded();

        (await _service.EnterAsync(Token)).ShouldBe(DesktopModeResult.NoStream);

        _did.ShouldBeEmpty();
    }

    [Fact]
    public async Task Transmissao_que_acaba_durante_a_entrada_nao_mostra_nada()
    {
        _live.GameOnScreen(_game, _game.Id * 10);
        _minimizer.OnMinimize = _live.StreamEnded;

        (await _service.EnterAsync(Token)).ShouldBe(DesktopModeResult.NoStream);

        _did.ShouldNotContain("cartão");
        _did.ShouldNotContain("mostra barra");
        _service.IsOn.ShouldBeFalse();
    }

    [Fact]
    public async Task Entrar_de_novo_nao_repete_nada()
    {
        await _service.EnterAsync(Token);
        _did.Clear();

        (await _service.EnterAsync(Token)).ShouldBe(DesktopModeResult.Opened);

        _did.ShouldBeEmpty();
    }

    [Fact]
    public async Task O_log_diz_o_que_houve_sem_titulo_de_janela()
    {
        await _service.EnterAsync(Token);

        _log.Lines(DiagnosticEvents.DesktopModeChanged).ShouldBe(["desktop mode: on (Playnite minimized, no game open)"]);
    }
}

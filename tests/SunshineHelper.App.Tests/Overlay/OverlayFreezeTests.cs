using Shouldly;
using SunshineHelper.Application.Overlay;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>The pause of the game on its own (ROADMAP Q1): what <see cref="OverlayFreeze"/> asks of
/// the pause service and when, without the overlay window around it.</summary>
public sealed class OverlayFreezeTests : OverlayHostTest
{
    private bool _overlayGone;

    private OverlayFreeze NewFreeze()
    {
        Start();
        var freeze = new OverlayFreeze(Services, Desktop, Clock, () => _overlayGone);
        Journal.Clear();
        return freeze;
    }

    private FakeTicker FreezeTimer => Clock.Tickers[^1];

    private async Task PauseTheGameAsync(OverlayFreeze freeze)
    {
        await freeze.PauseAsync(Env.Foreground, new TaskCompletionSource<string>());
        Journal.ShouldBe(["freeze:200"]);
    }

    [Fact]
    public async Task Pausa_pedida_congela_ao_pausar_e_retoma_ao_fechar()
    {
        var freeze = NewFreeze();
        freeze.BeginOpen(pauseGame: true).ShouldBeFalse();
        freeze.Requested.ShouldBeTrue();
        await PauseTheGameAsync(freeze);

        await freeze.ResumeOnCloseAsync();

        Journal.ShouldBe(["freeze:200", "unfreeze:200"]);
        freeze.Requested.ShouldBeFalse();
    }

    [Fact]
    public async Task Sem_pausa_pedida_fechar_nao_retoma_nada()
    {
        var freeze = NewFreeze();
        freeze.BeginOpen(pauseGame: false).ShouldBeFalse();
        freeze.Requested.ShouldBeFalse();

        await freeze.ResumeOnCloseAsync();

        Journal.ShouldBeEmpty();
    }

    [Fact]
    public async Task Jogo_mantido_pausado_atras_de_outra_janela_nao_e_pausado_de_novo_ao_abrir()
    {
        var freeze = NewFreeze();
        freeze.BeginOpen(pauseGame: true);
        await PauseTheGameAsync(freeze);
        freeze.Hold("chrome");

        bool holding = freeze.BeginOpen(pauseGame: true);

        holding.ShouldBeTrue();
        freeze.Requested.ShouldBeFalse();
    }

    [Fact]
    public async Task Limite_de_10_minutos_so_vale_depois_dos_10_minutos()
    {
        var freeze = NewFreeze();
        freeze.BeginOpen(pauseGame: true);
        await PauseTheGameAsync(freeze);

        Clock.Advance(TimeSpan.FromMinutes(9));
        (await freeze.CheckLimitAsync()).ShouldBeFalse();
        Journal.ShouldBe(["freeze:200"]);

        Clock.Advance(TimeSpan.FromMinutes(1.1));
        (await freeze.CheckLimitAsync()).ShouldBeTrue();
        Journal.ShouldBe(["freeze:200", "unfreeze:200"]);
    }

    [Fact]
    public async Task Sem_pausa_o_limite_nao_faz_nada()
    {
        var freeze = NewFreeze();
        freeze.BeginOpen(pauseGame: false);

        Clock.Advance(TimeSpan.FromMinutes(11));

        (await freeze.CheckLimitAsync()).ShouldBeFalse();
        Journal.ShouldBeEmpty();
    }

    [Fact]
    public async Task Jogo_mantido_pausado_volta_a_rodar_quando_esta_de_novo_na_frente_e_o_relogio_para()
    {
        var freeze = NewFreeze();
        freeze.BeginOpen(pauseGame: true);
        await PauseTheGameAsync(freeze);
        _overlayGone = true;
        Desktop.ForegroundProcessId = Other.Id;
        freeze.Hold("chrome");
        FreezeTimer.Running.ShouldBeTrue();

        FreezeTimer.Fire();
        Journal.ShouldBe(["freeze:200"]);

        Desktop.ForegroundProcessId = Game.Id;
        FreezeTimer.Fire();

        Journal.ShouldBe(["freeze:200", "unfreeze:200"]);
        FreezeTimer.Running.ShouldBeFalse();
    }

    [Fact]
    public async Task Com_o_overlay_aberto_o_jogo_mantido_pausado_nao_volta_so_por_estar_na_frente()
    {
        var freeze = NewFreeze();
        freeze.BeginOpen(pauseGame: true);
        await PauseTheGameAsync(freeze);
        _overlayGone = false;
        freeze.Hold("chrome");
        Desktop.ForegroundProcessId = Game.Id;

        FreezeTimer.Fire();

        Journal.ShouldBe(["freeze:200"]);
        FreezeTimer.Running.ShouldBeTrue();
    }

    [Fact]
    public async Task Soltar_para_trazer_o_jogo_para_a_frente_retoma_e_para_de_manter()
    {
        var freeze = NewFreeze();
        freeze.BeginOpen(pauseGame: true);
        await PauseTheGameAsync(freeze);
        freeze.Hold("chrome");

        await freeze.ReleaseAsync("the game is brought to the front");

        Journal.ShouldBe(["freeze:200", "unfreeze:200"]);
        FreezeTimer.Running.ShouldBeFalse();
        freeze.Requested.ShouldBeFalse();
    }
}

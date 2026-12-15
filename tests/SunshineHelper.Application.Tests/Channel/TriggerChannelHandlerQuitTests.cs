using Shouldly;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.CloseGame;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Protocol;
using Xunit;

namespace SunshineHelper.Application.Tests.Channel;

/// <summary>Only "Quit" in Moonlight asks the game to close (addendum 9 of
/// docs/adr/0016-fechar-jogo-pelo-controle.md, M35).</summary>
public sealed class TriggerChannelHandlerQuitTests
{
    private readonly FakeTimeProvider _time = new(QuitGameCloserTests.StreamStart);
    private readonly FakeSessionSnapshotStore _store = new();
    private readonly FakeGameEnvironment _env = new();
    private readonly QuitFakes _fakes = new();
    private QuitGameCloser? _closer;

    public TriggerChannelHandlerQuitTests()
    {
        _fakes.Flags.On = true;
        ProcessIdentity game = _env.Start(900, "delta-shipping", QuitGameCloserTests.StreamStart.AddMinutes(2));
        _env.ClosesPolitely.Add(game.Id);
        _fakes.Record(@"D:\Games\Delta");
        _fakes.Search.InFolder.Add(new FoundProcess(game, 9000, Elevated: false));
    }

    [Fact]
    public async Task Sair_do_jogo_pede_para_o_jogo_fechar()
    {
        using var handler = NewHandler();
        await StartAsync(handler);

        await EndAsync(handler, SessionEndReason.Cancel);

        (await _closer!.Running).ShouldBe(QuitCloseResult.Closed);
        _env.Calls.ShouldContain("closeWindow:900:9000");
    }

    [Fact]
    public async Task Fim_sem_motivo_vale_sair_do_jogo()
    {
        using var handler = NewHandler();
        await StartAsync(handler);

        await EndAsync(handler, reason: null);

        (await _closer!.Running).ShouldBe(QuitCloseResult.Closed);
    }

    [Theory]
    [InlineData(SessionEndReason.Disconnect)]
    [InlineData(SessionEndReason.SunshineExited)]
    public async Task Desconectar_ou_sunshine_encerrado_nao_fecham_o_jogo(string reason)
    {
        using var handler = NewHandler();
        await StartAsync(handler);

        await EndAsync(handler, reason);

        (await _closer!.Running).ShouldBeNull();
        _env.Calls.ShouldNotContain("closeWindow:900:9000");
    }

    // D-OVERLAY-FICA-APOS-RESTAURAR: "Restore now" sends a disconnect with the stream still on.
    [Theory]
    [InlineData(SessionEndReason.Cancel, 1)]
    [InlineData(null, 1)]
    [InlineData(SessionEndReason.SunshineExited, 1)]
    [InlineData(SessionEndReason.Disconnect, 0)]
    public async Task So_o_fim_que_encerra_a_transmissao_e_avisado(string? reason, int expected)
    {
        using var handler = NewHandler();
        int ended = 0;
        handler.StreamQuitAnswered += () => ended++;
        await StartAsync(handler);

        await EndAsync(handler, reason);

        ended.ShouldBe(expected);
    }

    [Fact]
    public async Task Interruptor_desligado_nao_fecha_o_jogo()
    {
        _fakes.Flags.On = false;
        using var handler = NewHandler();
        await StartAsync(handler);

        await EndAsync(handler, SessionEndReason.Cancel);

        (await _closer!.Running).ShouldBeNull();
        _env.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Segundo_fim_sem_sessao_nao_pede_de_novo()
    {
        using var handler = NewHandler();
        await StartAsync(handler);
        await EndAsync(handler, SessionEndReason.Cancel);
        await _closer!.Running;
        _env.Calls.Clear();

        ChannelResponse again = await handler.HandleAsync(
            new TriggerRequest { Op = TriggerOp.SessionEnd, Reason = SessionEndReason.Cancel },
            TestContext.Current.CancellationToken);

        again.State.ShouldBe(ChannelState.NothingToDo);
        _env.Calls.ShouldBeEmpty();
    }

    // F-11: "Back" on the tablet already ends the session as a plain disconnect, so "Quit" arrives
    // with no session on disk; the stream the disconnect kept (for a /resume) is what it uses.
    [Fact]
    public async Task Sair_do_jogo_depois_de_desconectar_fecha_o_jogo()
    {
        using var handler = NewHandler();
        await StartAsync(handler);
        await EndAsync(handler, SessionEndReason.Disconnect);

        await EndNothingAsync(handler, SessionEndReason.Cancel);

        (await _closer!.Running).ShouldBe(QuitCloseResult.Closed);
        _env.Calls.ShouldContain("closeWindow:900:9000");
    }

    [Fact]
    public async Task Sair_do_jogo_sem_motivo_depois_de_desconectar_fecha_o_jogo()
    {
        using var handler = NewHandler();
        await StartAsync(handler);
        await EndAsync(handler, SessionEndReason.Disconnect);

        await EndNothingAsync(handler, reason: null);

        (await _closer!.Running).ShouldBe(QuitCloseResult.Closed);
    }

    [Fact]
    public async Task Retomar_depois_de_desconectar_nao_fecha_e_o_fim_seguinte_fecha()
    {
        using var handler = NewHandler();
        await StartAsync(handler);
        await EndAsync(handler, SessionEndReason.Disconnect);

        ChannelResponse resumed = await handler.HandleAsync(
            new TriggerRequest
            {
                Op = TriggerOp.SessionStart,
                Reason = SessionStartReason.Resume,
                Client = new ClientInfo { Name = "Tablet" },
            },
            TestContext.Current.CancellationToken);
        resumed.Ok.ShouldBeTrue();
        _env.Calls.ShouldNotContain("closeWindow:900:9000");

        await EndAsync(handler, SessionEndReason.Cancel);

        (await _closer!.Running).ShouldBe(QuitCloseResult.Closed);
    }

    [Fact]
    public async Task Fim_depois_de_desconectar_e_nova_transmissao_usa_a_origem_nova()
    {
        using var handler = NewHandler();
        await StartAsync(handler);
        await EndAsync(handler, SessionEndReason.Disconnect);

        // A new stream (not a resume) forgets the kept one, and the game started before it is
        // protected: "started during the stream" no longer holds.
        _time.Now = QuitGameCloserTests.StreamStart.AddMinutes(60);
        ChannelResponse started = await handler.HandleAsync(
            new TriggerRequest { Op = TriggerOp.SessionStart, Client = new ClientInfo { Name = "Tablet" } },
            TestContext.Current.CancellationToken);
        started.Ok.ShouldBeTrue();

        await EndAsync(handler, SessionEndReason.Cancel);

        (await _closer!.Running).ShouldBeNull();
        _env.Calls.ShouldNotContain("closeWindow:900:9000");
    }

    [Fact]
    public async Task Sair_do_jogo_repetido_depois_de_desconectar_nao_pede_de_novo()
    {
        using var handler = NewHandler();
        await StartAsync(handler);
        await EndAsync(handler, SessionEndReason.Disconnect);
        await EndNothingAsync(handler, SessionEndReason.Cancel);
        await _closer!.Running;
        _env.Calls.Clear();

        await EndNothingAsync(handler, SessionEndReason.Cancel);

        _env.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Interruptor_desligado_depois_de_desconectar_nao_fecha_o_jogo()
    {
        _fakes.Flags.On = false;
        using var handler = NewHandler();
        await StartAsync(handler);
        await EndAsync(handler, SessionEndReason.Disconnect);

        await EndNothingAsync(handler, SessionEndReason.Cancel);

        (await _closer!.Running).ShouldBeNull();
        _env.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Sair_do_jogo_sem_sessao_e_sem_desconexao_nao_fecha_nada()
    {
        using var handler = NewHandler();

        await EndNothingAsync(handler, SessionEndReason.Cancel);

        (await _closer!.Running).ShouldBeNull();
        _env.Calls.ShouldBeEmpty();
    }

    private static async Task EndNothingAsync(TriggerChannelHandler handler, string? reason)
    {
        ChannelResponse response = await handler.HandleAsync(
            new TriggerRequest { Op = TriggerOp.SessionEnd, Reason = reason },
            TestContext.Current.CancellationToken);
        response.State.ShouldBe(ChannelState.NothingToDo);
    }

    private TriggerChannelHandler NewHandler()
    {
        var profile = TestProfiles.FollowClient();
        var settings = new AppSettings
        {
            SchemaVersion = SettingsSchema.CurrentVersion,
            DefaultProfileId = profile.Id,
            Profiles = [profile],
            Launcher = new LauncherSettings { ProcessNames = ["Playnite.FullscreenApp"] },
        };
        var provider = new FakeCurrentSettingsProvider(settings);
        var orchestrator = new SessionOrchestrator(
            [new FakeEnvironmentModule("display", 1)], _store, new FakeBootIdentityProvider(), _time);
        _closer = _fakes.NewCloser(_env, provider);
        return new TriggerChannelHandler(orchestrator, provider, quitCloser: _closer);
    }

    private async Task StartAsync(TriggerChannelHandler handler)
    {
        ChannelResponse response = await handler.HandleAsync(
            new TriggerRequest { Op = TriggerOp.SessionStart, Client = new ClientInfo { Name = "Tablet" } },
            TestContext.Current.CancellationToken);
        response.Ok.ShouldBeTrue();
        _time.Now = QuitGameCloserTests.StreamStart.AddMinutes(30);
    }

    private static async Task EndAsync(TriggerChannelHandler handler, string? reason)
    {
        ChannelResponse response = await handler.HandleAsync(
            new TriggerRequest { Op = TriggerOp.SessionEnd, Reason = reason },
            TestContext.Current.CancellationToken);
        response.State.ShouldBe(ChannelState.Reverted);
    }
}

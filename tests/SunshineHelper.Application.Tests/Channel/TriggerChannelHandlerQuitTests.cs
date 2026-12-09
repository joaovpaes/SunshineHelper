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
        ProcessIdentity game = _env.Start(900, "b1-Win64-Shipping", QuitGameCloserTests.StreamStart.AddMinutes(2));
        _env.ClosesPolitely.Add(game.Id);
        _fakes.Record(@"D:\Games\Wukong");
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

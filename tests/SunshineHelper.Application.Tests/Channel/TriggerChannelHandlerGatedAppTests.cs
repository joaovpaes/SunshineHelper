using Shouldly;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Protocol;
using Xunit;

namespace SunshineHelper.Application.Tests.Channel;

/// <summary>PV14 (D-SESSAO-APP-DESKTOP): the modules learn whether the stream is the one of the app that opens through
/// the gate, at the start and at every change in the middle.</summary>
public class TriggerChannelHandlerGatedAppTests
{
    private readonly FakeEnvironmentModule _module = new("cursor", 1);
    private readonly FakeSessionSnapshotStore _store = new();
    private readonly FakeGatedAppCheck _check = new("Playnite");

    [Fact]
    public async Task App_aberto_pelo_porteiro_chega_aos_modulos()
    {
        using var handler = NewHandler(_check);

        await handler.HandleAsync(Start("Playnite"), Token);

        _module.LastDesired!.GatedApp.ShouldBeTrue();
        _check.Asked.ShouldBe(["Playnite"]);
    }

    [Fact]
    public async Task App_Desktop_nao_conta()
    {
        using var handler = NewHandler(_check);

        await handler.HandleAsync(Start("Desktop"), Token);

        _module.LastDesired!.GatedApp.ShouldBeFalse();
    }

    [Fact]
    public async Task Trigger_antigo_sem_o_nome_do_app_nao_conta()
    {
        using var handler = NewHandler(_check);

        await handler.HandleAsync(Start(app: null), Token);

        _module.LastDesired!.GatedApp.ShouldBeFalse();
    }

    [Fact]
    public async Task Sem_a_checagem_nada_conta()
    {
        using var handler = NewHandler(check: null);

        await handler.HandleAsync(Start("Playnite"), Token);

        _module.LastDesired!.GatedApp.ShouldBeFalse();
    }

    [Fact]
    public async Task Troca_no_meio_da_sessao_mantem_o_app_do_comeco()
    {
        using var handler = NewHandler(_check);
        await handler.HandleAsync(Start("Playnite"), Token);
        string sessionId = SessionSnapshotSerializer.Deserialize(_store.Content!).SessionId;

        // The overlay builds the new environment without knowing the app.
        var active = new ActiveEnvironment { ProfileId = "outro", Environment = new DesiredEnvironment { FpsLimit = 30 } };
        var result = await handler.ChangeEnvironmentIfCurrentAsync(sessionId, active, Token);

        result.Status.ShouldBe(SessionChangeStatus.Changed);
        _module.LastDesired!.GatedApp.ShouldBeTrue();
        _module.LastDesired.FpsLimit.ShouldBe(30);
    }

    // D-RETOMADA-SEM-FUNDO: a /resume comes from Sunshine's log, which does not name the app.
    [Theory]
    [InlineData("Playnite", "Sala", true)]
    [InlineData("Playnite", "Tablet", true)]   // the app Sunshine resumes is the same one on any device
    [InlineData("Desktop", "Sala", false)]
    public async Task Retomada_vale_o_app_de_antes_da_pausa(string app, string resumedBy, bool gated)
    {
        using var handler = NewHandler(_check);

        await handler.HandleAsync(Start(app), Token);
        for (int i = 0; i < 2; i++)
        {
            await handler.HandleAsync(End(SessionEndReason.Disconnect), Token);
            await handler.HandleAsync(Start(app: null, resumedBy, SessionStartReason.Resume), Token);

            _module.LastDesired!.GatedApp.ShouldBe(gated);
        }
    }

    [Fact]
    public async Task Conexao_nova_sem_nome_nao_herda_o_app_da_pausa()
    {
        using var handler = NewHandler(_check);

        await handler.HandleAsync(Start("Playnite"), Token);
        await handler.HandleAsync(End(SessionEndReason.Disconnect), Token);
        await handler.HandleAsync(Start(app: null), Token);

        _module.LastDesired!.GatedApp.ShouldBeFalse();
    }

    [Fact]
    public async Task Retomada_depois_de_encerrar_nao_herda_o_app()
    {
        using var handler = NewHandler(_check);

        await handler.HandleAsync(Start("Playnite"), Token);
        await handler.HandleAsync(End(SessionEndReason.Cancel), Token);
        await handler.HandleAsync(Start(app: null, "Sala", SessionStartReason.Resume), Token);

        _module.LastDesired!.GatedApp.ShouldBeFalse();
    }

    private TriggerChannelHandler NewHandler(IGatedAppCheck? check)
    {
        var orchestrator = new SessionOrchestrator([_module], _store, new FakeBootIdentityProvider(), TimeProvider.System);
        var profile = TestProfiles.FollowClient();
        var settings = new AppSettings
        {
            SchemaVersion = SettingsSchema.CurrentVersion,
            DefaultProfileId = profile.Id,
            Profiles = [profile],
        };
        return new TriggerChannelHandler(orchestrator, new FakeCurrentSettingsProvider(settings), gatedApp: check);
    }

    private static TriggerRequest End(string reason) => new() { Op = TriggerOp.SessionEnd, Reason = reason };

    private static TriggerRequest Start(string? app, string client = "Sala", string? reason = null) => new()
    {
        Op = TriggerOp.SessionStart,
        Reason = reason,
        Client = new ClientInfo { Name = client, Width = 1920, Height = 1080, Fps = 60, Hdr = false, App = app },
        WaitMs = 30_000,
    };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private sealed class FakeGatedAppCheck(string gatedName) : IGatedAppCheck
    {
        public List<string?> Asked { get; } = [];

        public bool OpensThroughGate(string? appName)
        {
            Asked.Add(appName);
            return string.Equals(appName, gatedName, StringComparison.Ordinal);
        }
    }
}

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

/// <summary>The overlay's way into the orchestrator (docs/adr/0018-trocar-perfil-no-meio-da-sessao.md):
/// through the same queue as the pipe, for the session in progress only, and never
/// running the launcher again.</summary>
public class TriggerChannelHandlerChangeTests
{
    [Fact]
    public async Task Troca_da_sessao_atual_muda_o_ambiente_e_deixa_o_launcher_de_fora()
    {
        var (handler, display, launcher, store) = await StartedAsync();
        using (handler)
        {
            display.ApplyValue = "applied-2";
            launcher.ApplyValue = "applied-2";

            var result = await handler.ChangeEnvironmentIfCurrentAsync(SessionId(store), Active(), TestContext.Current.CancellationToken);

            result.Status.ShouldBe(SessionChangeStatus.Changed);
            display.Value.ShouldBe("applied-2");
            launcher.Value.ShouldBe(FakeEnvironmentModule.Applied);
        }
    }

    [Fact]
    public async Task Troca_de_outra_sessao_e_recusada()
    {
        var (handler, display, _, _) = await StartedAsync();
        using (handler)
        {
            display.ApplyValue = "applied-2";

            var result = await handler.ChangeEnvironmentIfCurrentAsync("outra-sessao", Active(), TestContext.Current.CancellationToken);

            result.Status.ShouldBe(SessionChangeStatus.Refused);
            display.Value.ShouldBe(FakeEnvironmentModule.Applied);
        }
    }

    [Fact]
    public async Task Troca_depois_do_fim_da_sessao_e_recusada()
    {
        var (handler, display, _, store) = await StartedAsync();
        using (handler)
        {
            string sessionId = SessionId(store);
            await handler.HandleAsync(new TriggerRequest { Op = TriggerOp.SessionEnd }, TestContext.Current.CancellationToken);

            var result = await handler.ChangeEnvironmentIfCurrentAsync(sessionId, Active(), TestContext.Current.CancellationToken);

            result.Status.ShouldBe(SessionChangeStatus.Refused);
            display.Value.ShouldBe(FakeEnvironmentModule.Original);
        }
    }

    // CE5 (ADR 0070): what the desktop mode shows and hides never runs next to the start or the end of a stream.
    [Fact]
    public async Task O_que_o_modo_desktop_mostra_espera_a_vez_na_fila_da_transmissao()
    {
        var (handler, display, _, _) = await StartedAsync();
        using (handler)
        {
            var hold = new TaskCompletionSource();
            Task shown = handler.RunInTurnAsync(_ => hold.Task, TestContext.Current.CancellationToken);

            Task<ChannelResponse> end = handler.HandleAsync(new TriggerRequest { Op = TriggerOp.SessionEnd }, TestContext.Current.CancellationToken);
            end.IsCompleted.ShouldBeFalse();
            display.Value.ShouldBe(FakeEnvironmentModule.Applied, "the end waits its turn");

            hold.SetResult();
            await shown;
            (await end).Ok.ShouldBeTrue();
            display.Value.ShouldBe(FakeEnvironmentModule.Original);
        }
    }

    private static async Task<(TriggerChannelHandler Handler, FakeEnvironmentModule Display, FakeEnvironmentModule Launcher, FakeSessionSnapshotStore Store)> StartedAsync()
    {
        var display = new FakeEnvironmentModule("display", 2);
        var launcher = new FakeEnvironmentModule(LauncherModule.ModuleId, 4);
        var store = new FakeSessionSnapshotStore();
        var orchestrator = new SessionOrchestrator([display, launcher], store, new FakeBootIdentityProvider(), TimeProvider.System);
        var profile = TestProfiles.FollowClient();
        var settings = new AppSettings
        {
            SchemaVersion = SettingsSchema.CurrentVersion,
            DefaultProfileId = profile.Id,
            Profiles = [profile],
        };
        var handler = new TriggerChannelHandler(orchestrator, new FakeCurrentSettingsProvider(settings));

        await orchestrator.ApplyAsync(profile, TestProfiles.Request(), TestContext.Current.CancellationToken);
        return (handler, display, launcher, store);
    }

    private static string SessionId(FakeSessionSnapshotStore store) =>
        SessionSnapshotSerializer.Deserialize(store.Content!).SessionId;

    private static ActiveEnvironment Active() => new()
    {
        ProfileId = "outro",
        Environment = new DesiredEnvironment { FpsLimit = 30 },
    };
}

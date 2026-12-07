using Shouldly;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Protocol;
using Xunit;

namespace SunshineHelper.Application.Tests.Channel;

/// <summary>A /resume of the same client keeps when the stream began (addendum 8 of
/// docs/adr/0016-fechar-jogo-pelo-controle.md, F-8).</summary>
public sealed class TriggerChannelHandlerResumeTests
{
    private static readonly DateTimeOffset _firstStart = new(2026, 12, 6, 15, 57, 54, TimeSpan.Zero);

    private readonly FakeTimeProvider _time = new(_firstStart);
    private readonly FakeSessionSnapshotStore _store = new();

    [Fact]
    public async Task AResumeOfTheSameClientKeepsTheFirstStart()
    {
        using var handler = NewHandler();

        await StartAsync(handler, "Tablet");
        _time.Now = _firstStart.AddMinutes(16);
        await EndAsync(handler, SessionEndReason.Disconnect);
        _time.Now = _firstStart.AddMinutes(17);
        await StartAsync(handler, "Tablet", SessionStartReason.Resume);

        (await SinceAsync()).ShouldBe(_firstStart);
    }

    [Fact]
    public async Task AResumeOfAnotherClientStartsAgain()
    {
        using var handler = NewHandler();

        await StartAsync(handler, "Tablet");
        await EndAsync(handler, SessionEndReason.Disconnect);
        _time.Now = _firstStart.AddMinutes(17);
        await StartAsync(handler, "Sala", SessionStartReason.Resume);

        (await SinceAsync()).ShouldBe(_firstStart.AddMinutes(17));
    }

    [Fact]
    public async Task ANewConnectionAfterADisconnectStartsAgain()
    {
        using var handler = NewHandler();

        await StartAsync(handler, "Tablet");
        await EndAsync(handler, SessionEndReason.Disconnect);
        _time.Now = _firstStart.AddMinutes(17);
        await StartAsync(handler, "Tablet");

        (await SinceAsync()).ShouldBe(_firstStart.AddMinutes(17));
    }

    [Fact]
    public async Task AResumeAfterACancelStartsAgain()
    {
        using var handler = NewHandler();

        await StartAsync(handler, "Tablet");
        await EndAsync(handler, SessionEndReason.Cancel);
        _time.Now = _firstStart.AddMinutes(17);
        await StartAsync(handler, "Tablet", SessionStartReason.Resume);

        (await SinceAsync()).ShouldBe(_firstStart.AddMinutes(17));
    }

    [Fact]
    public async Task ASecondResumeStillKeepsTheFirstStart()
    {
        using var handler = NewHandler();

        await StartAsync(handler, "Tablet");
        for (int i = 1; i <= 2; i++)
        {
            await EndAsync(handler, SessionEndReason.Disconnect);
            _time.Now = _firstStart.AddMinutes(10 * i);
            await StartAsync(handler, "Tablet", SessionStartReason.Resume);
        }

        (await SinceAsync()).ShouldBe(_firstStart);
    }

    private TriggerChannelHandler NewHandler()
    {
        var profile = TestProfiles.FollowClient();
        var settings = new AppSettings
        {
            SchemaVersion = SettingsSchema.CurrentVersion,
            DefaultProfileId = profile.Id,
            Profiles = [profile],
        };
        var orchestrator = new SessionOrchestrator(
            [new FakeEnvironmentModule("display", 1)], _store, new FakeBootIdentityProvider(), _time);
        return new TriggerChannelHandler(orchestrator, new FakeCurrentSettingsProvider(settings));
    }

    private static async Task StartAsync(TriggerChannelHandler handler, string client, string? reason = null)
    {
        ChannelResponse response = await handler.HandleAsync(
            new TriggerRequest { Op = TriggerOp.SessionStart, Reason = reason, Client = new ClientInfo { Name = client } },
            TestContext.Current.CancellationToken);
        response.Ok.ShouldBeTrue();
    }

    private static async Task EndAsync(TriggerChannelHandler handler, string reason)
    {
        ChannelResponse response = await handler.HandleAsync(
            new TriggerRequest { Op = TriggerOp.SessionEnd, Reason = reason },
            TestContext.Current.CancellationToken);
        response.State.ShouldBe(ChannelState.Reverted);
    }

    private async Task<DateTimeOffset?> SinceAsync() =>
        (await new SessionStatusReader(_store).ReadAsync(TestContext.Current.CancellationToken)).Since;
}

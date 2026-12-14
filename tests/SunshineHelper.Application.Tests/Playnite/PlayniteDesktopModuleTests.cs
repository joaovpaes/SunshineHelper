using Shouldly;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Protocol;
using Xunit;

namespace SunshineHelper.Application.Tests.Playnite;

public sealed class PlayniteDesktopModuleTests
{
    private readonly FakeDesktop _desktop = new();
    private readonly FakeFlags _flags = new();

    [Theory]
    [InlineData(true, ApplyStatus.Changed)]
    [InlineData(false, ApplyStatus.NothingToDo)]
    public async Task IsRevertedAtTheEndOnlyWithTheSwitchOn(bool on, ApplyStatus expected)
    {
        _flags.On = on;

        ApplyOutcome outcome = await Module().ApplyAsync(new DesiredEnvironment(), TestContext.Current.CancellationToken);

        outcome.Status.ShouldBe(expected);
        _desktop.Started.ShouldBeEmpty();
    }

    [Fact]
    public async Task ReopensTheDesktopPlayniteTheGateClosedAndForgetsTheMark()
    {
        _desktop.Mark = new PlayniteDesktopMark(@"C:\p\Playnite.DesktopApp.exe", FromThisBoot: true);

        RevertOutcome outcome = await RevertAsync();

        outcome.Reverted.ShouldBeTrue();
        outcome.ErrorMessage.ShouldBeNull();
        _desktop.Started.ShouldBe([@"C:\p\Playnite.DesktopApp.exe"]);
        _desktop.Mark.ShouldBeNull();
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    public async Task ForgetsAMarkThatIsOldOrNoLongerNeeded(bool desktopOpen, bool thisBoot, bool fullscreenOpen)
    {
        _desktop.Mark = new PlayniteDesktopMark("x", thisBoot);
        _desktop.DesktopOpen = desktopOpen;
        _desktop.FullscreenOpen = fullscreenOpen;

        await RevertAsync();

        _desktop.Started.ShouldBeEmpty();
        _desktop.Mark.ShouldBeNull();
    }

    [Fact]
    public async Task KeepsTheMarkWhileFullscreenPlayniteStillRuns()
    {
        // Opening the desktop one now would switch Playnite's mode and end the stream.
        _desktop.Mark = new PlayniteDesktopMark("x", FromThisBoot: true);
        _desktop.FullscreenOpen = true;

        await RevertAsync();

        _desktop.Started.ShouldBeEmpty();
        _desktop.Mark.ShouldNotBeNull();
    }

    [Fact]
    public async Task WarnsAndForgetsTheMarkWhenPlayniteCannotBeStarted()
    {
        // Never a failed revert: that would keep the snapshot and block the next session.
        _desktop.Mark = new PlayniteDesktopMark("x", FromThisBoot: true);
        _desktop.StartFailure = "FileNotFoundException";

        RevertOutcome outcome = await RevertAsync();

        outcome.Reverted.ShouldBeTrue();
        outcome.ErrorMessage.ShouldNotBeNull();
        _desktop.Mark.ShouldBeNull();
    }

    [Fact]
    public async Task DoesNothingWithoutAMark()
    {
        RevertOutcome outcome = await RevertAsync();

        outcome.Reverted.ShouldBeTrue();
        _desktop.Started.ShouldBeEmpty();
    }

    [Fact]
    public async Task ReopensOnQuitAfterTheDisconnectAlreadyRevertedTheSession()
    {
        // AP4, 2026-12-14: Moonlight leaves the stream before "Quit", so the disconnect reverts the session
        // with fullscreen Playnite still open, and the quit finds nothing left to revert.
        _flags.On = true;
        _desktop.Mark = new PlayniteDesktopMark("x", FromThisBoot: true);
        _desktop.FullscreenOpen = true;
        using var handler = NewHandler();
        await SendAsync(handler, TriggerOp.SessionStart);
        await SendAsync(handler, TriggerOp.SessionEnd, SessionEndReason.Disconnect);
        _desktop.Started.ShouldBeEmpty();

        _desktop.FullscreenOpen = false;
        ChannelResponse quit = await SendAsync(handler, TriggerOp.SessionEnd);

        quit.State.ShouldBe(ChannelState.NothingToDo);
        _desktop.Started.ShouldBe(["x"]);
        _desktop.Mark.ShouldBeNull();
    }

    [Fact]
    public async Task ADisconnectWithNothingToRevertDoesNotReopen()
    {
        // The client may still resume: only the real end of the stream reopens.
        _desktop.Mark = new PlayniteDesktopMark("x", FromThisBoot: true);
        using var handler = NewHandler();

        await SendAsync(handler, TriggerOp.SessionEnd, SessionEndReason.Disconnect);

        _desktop.Started.ShouldBeEmpty();
        _desktop.Mark.ShouldNotBeNull();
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
        PlayniteDesktopModule module = Module();
        var orchestrator = new SessionOrchestrator(
            [module], new FakeSessionSnapshotStore(), new FakeBootIdentityProvider(), new FakeTimeProvider(DateTimeOffset.UnixEpoch));
        return new TriggerChannelHandler(orchestrator, new FakeCurrentSettingsProvider(settings), playniteDesktop: module);
    }

    private static Task<ChannelResponse> SendAsync(TriggerChannelHandler handler, string op, string? reason = null) =>
        handler.HandleAsync(
            new TriggerRequest { Op = op, Reason = reason, Client = new ClientInfo { Name = "Tablet" } },
            TestContext.Current.CancellationToken);

    private PlayniteDesktopModule Module() => new(_desktop, _flags, new RecordingLog());

    private async Task<RevertOutcome> RevertAsync()
    {
        PlayniteDesktopModule module = Module();
        ModuleSnapshot snapshot = await module.CaptureAsync(TestContext.Current.CancellationToken);
        return await module.RevertAsync(snapshot, TestContext.Current.CancellationToken);
    }

    private sealed class FakeFlags : IFeatureFlags
    {
        public bool On { get; set; }

        public bool IsEnabled(string key) => On && key == FeatureCatalog.RestartDesktopPlayniteKey;
    }

    private sealed class RecordingLog : IDiagnosticLog
    {
        public void Write(DiagnosticLevel level, string area, string message)
        {
        }
    }

    private sealed class FakeDesktop : IPlayniteDesktop
    {
        public PlayniteDesktopMark? Mark { get; set; }

        public bool DesktopOpen { get; set; }

        public bool FullscreenOpen { get; set; }

        public string? StartFailure { get; set; }

        public List<string> Started { get; } = [];

        public PlayniteDesktopMark? ReadMark() => Mark;

        public void DeleteMark() => Mark = null;

        public bool DesktopRunning() => DesktopOpen;

        public bool FullscreenRunning() => FullscreenOpen;

        public string? Start(string program)
        {
            Started.Add(program);
            return StartFailure;
        }
    }
}

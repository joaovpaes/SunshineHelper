using Shouldly;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Protocol;
using Xunit;

namespace SunshineHelper.Application.Tests.Session;

/// <summary>Every failure the orchestrator catches leaves its reason in <c>app.log</c> (REF3). The answer to the caller is not
/// enough: at startup nobody writes it down, and once the Trigger stops waiting nobody reads it.</summary>
public class SessionOrchestratorFailureLogTests
{
    private const string Reason = "the reason";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static (OrchestratorTest Test, ListDiagnosticLog Log, SessionOrchestrator Orchestrator) Build()
    {
        var test = new OrchestratorTest();
        var log = new ListDiagnosticLog();
        return (test, log, new SessionOrchestrator(test.Modules, test.Store, test.Boot, TimeProvider.System, log));
    }

    private static void ShouldSayOnce(ListDiagnosticLog log, DiagnosticEvent code, DiagnosticLevel level, string text)
    {
        var line = log.Coded.Where(entry => entry.Event == code).ShouldHaveSingleItem();
        line.Level.ShouldBe(level);
        line.Message.ShouldContain(text);
    }

    [Fact]
    public async Task A_snapshot_that_cannot_be_read_says_why_when_restoring()
    {
        var (test, log, orchestrator) = Build();
        test.Store.ThrowOnRead = new IOException(Reason);

        var result = await orchestrator.RestoreAsync(Token);

        result.Status.ShouldBe(RestoreStatus.Failed);
        ShouldSayOnce(log, DiagnosticEvents.SnapshotNotRead, DiagnosticLevel.Error, Reason);
    }

    [Fact]
    public async Task A_snapshot_this_version_does_not_understand_says_why_and_stays_on_disk()
    {
        var (test, log, orchestrator) = Build();
        test.Store.Content = "{ broken";

        var result = await orchestrator.RestoreAsync(Token);

        result.Status.ShouldBe(RestoreStatus.Failed);
        test.Store.Content.ShouldBe("{ broken");
        ShouldSayOnce(log, DiagnosticEvents.SnapshotNotRead, DiagnosticLevel.Error, result.Problems.ShouldHaveSingleItem());
    }

    /// <summary>Asked when Sunshine goes away: with no answer the PC is not put back, and the log said "nothing to do".</summary>
    [Fact]
    public async Task Not_knowing_which_session_is_on_disk_says_why()
    {
        var (test, log, orchestrator) = Build();
        test.Store.ThrowOnRead = new IOException(Reason);

        (await orchestrator.ReadSessionIdAsync(Token)).ShouldBeNull();

        ShouldSayOnce(log, DiagnosticEvents.SnapshotNotRead, DiagnosticLevel.Warning, Reason);
    }

    [Fact]
    public async Task Not_knowing_when_the_stream_began_says_why()
    {
        var (test, log, orchestrator) = Build();
        test.Store.ThrowOnRead = new UnauthorizedAccessException(Reason);

        (await orchestrator.ReadStreamOriginAsync(Token)).ShouldBeNull();

        ShouldSayOnce(log, DiagnosticEvents.SnapshotNotRead, DiagnosticLevel.Warning, Reason);
    }

    [Theory]
    [InlineData(0, SessionApplyStatus.Failed)] // the first write: nothing was changed yet
    [InlineData(2, SessionApplyStatus.Failed)] // in the middle: everything goes back
    [InlineData(6, SessionApplyStatus.Applied)] // after the last module: the session goes on
    public async Task Every_write_of_the_snapshot_that_fails_says_why(int working, SessionApplyStatus expected)
    {
        var (test, log, orchestrator) = Build();
        test.Store.FailWriteAfter = working;

        var result = await orchestrator.ApplyAsync(TestProfiles.FollowClient(), TestProfiles.Request(), Token);

        result.Status.ShouldBe(expected);
        string[] lines = log.Lines(DiagnosticEvents.SnapshotNotWritten);
        lines.Length.ShouldBe(test.Store.WriteCount - working);
        lines.ShouldAllBe(line => line.Contains("Não há espaço em disco.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_snapshot_that_cannot_be_deleted_says_why_even_with_nothing_to_undo()
    {
        var (test, log, orchestrator) = Build();
        foreach (var module in test.Modules)
        {
            module.ApplyDoesNothing = true;
        }

        await orchestrator.ApplyAsync(TestProfiles.FollowClient(), TestProfiles.Request(), Token);
        test.Store.ThrowOnDelete = new IOException(Reason);

        var result = await orchestrator.RestoreAsync(Token);

        result.Status.ShouldBe(RestoreStatus.Restored);
        ShouldSayOnce(log, DiagnosticEvents.SnapshotNotDeleted, DiagnosticLevel.Warning, Reason);
    }

    [Theory]
    [InlineData(true)] // the state of the PC could not be read: nothing was changed yet
    [InlineData(false)] // a module failed and could not be put back
    public async Task A_start_that_cannot_go_on_says_why_and_whether_the_PC_went_back(bool restored)
    {
        var (test, log, orchestrator) = Build();
        test.Modules[1].CaptureThrows = restored ? new InvalidOperationException(Reason) : null;
        test.Modules[1].ApplyThrows = new InvalidOperationException(Reason);
        test.Modules[1].RevertFails = "module b is stuck";

        var result = await orchestrator.ApplyAsync(TestProfiles.FollowClient(), TestProfiles.Request(), Token);

        result.Status.ShouldBe(SessionApplyStatus.Failed);
        result.EnvironmentRestored.ShouldBe(restored);
        ShouldSayOnce(log, DiagnosticEvents.SessionStartFailed, DiagnosticLevel.Error, Reason);
        ShouldSayOnce(log, DiagnosticEvents.SessionStartFailed, DiagnosticLevel.Error, $"environment restored: {restored}");
    }

    /// <summary>The Trigger answers at its deadline so that the stream opens (P3). What fails after that has no other way to be known.</summary>
    [Fact]
    public async Task A_start_that_fails_after_the_trigger_stopped_waiting_still_says_why()
    {
        var log = new ListDiagnosticLog();
        var slow = new GatedApplyModule();
        var fullDisk = new FakeSessionSnapshotStore { FailWriteAfter = 2 };
        var orchestrator = new SessionOrchestrator([slow, new FakeEnvironmentModule("b", 2)], fullDisk, new FakeBootIdentityProvider(), TimeProvider.System, log);
        var profile = TestProfiles.FollowClient();
        var settings = new AppSettings { SchemaVersion = SettingsSchema.CurrentVersion, DefaultProfileId = profile.Id, Profiles = [profile] };
        using var handler = new TriggerChannelHandler(orchestrator, new FakeCurrentSettingsProvider(settings), log);

        var answer = await handler.HandleAsync(
            new TriggerRequest { Op = TriggerOp.SessionStart, Client = new ClientInfo { Name = "Sala" }, WaitMs = 1 }, Token);
        slow.Release();
        await handler.HandleAsync(new TriggerRequest { Op = TriggerOp.SessionEnd }, Token); // waits for the start to be over

        answer.State.ShouldBe(ChannelState.Timeout);
        ShouldSayOnce(log, DiagnosticEvents.SessionStartFailed, DiagnosticLevel.Error, "Não há espaço em disco.");
    }

    [Fact]
    public async Task A_boot_that_cannot_be_identified_says_why_and_everything_still_goes_back()
    {
        var (test, log, orchestrator) = Build();
        await orchestrator.ApplyAsync(TestProfiles.FollowClient(), TestProfiles.Request(), Token);
        test.Boot.Throws = new InvalidOperationException(Reason);

        var result = await orchestrator.RestoreAsync(Token);

        result.Status.ShouldBe(RestoreStatus.Restored);
        test.StepsOf("revert").ShouldBe("c:revert,b:revert,a:revert");
        ShouldSayOnce(log, DiagnosticEvents.BootNotIdentified, DiagnosticLevel.Warning, Reason);
    }

    [Fact]
    public async Task A_session_where_nothing_fails_writes_none_of_these_lines()
    {
        var (_, log, orchestrator) = Build();

        await orchestrator.ApplyAsync(TestProfiles.FollowClient(), TestProfiles.Request(), Token);
        await orchestrator.ReadSessionIdAsync(Token);
        await orchestrator.ReadStreamOriginAsync(Token);
        await orchestrator.RestoreAsync(Token);
        (await orchestrator.ReadSessionIdAsync(Token)).ShouldBeNull();

        log.Events.ShouldBe([DiagnosticEvents.SessionSummary]);
        log.Entries.ShouldAllBe(entry => entry.Level == DiagnosticLevel.Info);
    }
}

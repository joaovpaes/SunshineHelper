using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Tests.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Launcher;

public sealed class LaunchWaitServiceTests
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 5, 20, 0, 0, TimeSpan.Zero));
    private readonly RecordingLog _log = new();

    [Fact]
    public async Task WaitsForACopyThatWasAlreadyOpenToClose()
    {
        // Already open: the copy the gate starts hands over and exits, the older one stays.
        var target = new FakeTarget(openBefore: true, true, true, true, false, false);

        await RunAsync(target);

        target.Readings.ShouldBe(5);
        _log.Lines.ShouldBe(
        [
            "launchWait: started 'Playnite.FullscreenApp.exe'; an instance was already open: yes",
            "launchWait: ending ('Playnite.FullscreenApp.exe'): closed",
        ]);
    }

    [Fact]
    public async Task LetsGoWhenTheProgramNeverShowsUp()
    {
        var target = new FakeTarget(openBefore: false);

        await RunAsync(target);

        target.Readings.ShouldBe(31);
        _log.Lines.Last().ShouldEndWith("never appeared");
    }

    [Fact]
    public async Task LetsGoAtOnceWhenTheProgramCannotBeStarted()
    {
        var target = new FakeTarget(openBefore: false) { StartFailure = "file not found" };

        await RunAsync(target);

        target.Readings.ShouldBe(0);
        _log.Lines.ShouldBe(["launchWait: ending ('Playnite.FullscreenApp.exe'): failed to start (file not found)"]);
    }

    [Fact]
    public async Task ReopensAnOpenPlayniteAsItsOwnChild()
    {
        var probe = new FakeProbe();
        var target = new FakeTarget(openBefore: true, true, true, false, false) { ClosesAfterShutdown = probe };

        await RunAsync(target, probe);

        probe.ShutdownRequests.ShouldBe(1);
        _log.Lines[0].ShouldStartWith("launchWait: reopening 'Playnite.FullscreenApp.exe': it closed in ");
        _log.Lines[1].ShouldBe("launchWait: started 'Playnite.FullscreenApp.exe'; an instance was already open: no");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task KeepsTheOldWayWhileAGameRuns(bool desktop)
    {
        var probe = new FakeProbe { Desktop = desktop, Game = true };
        var target = new FakeTarget(openBefore: true, true, false, false);

        await RunAsync(target, probe);

        probe.ShutdownRequests.ShouldBe(0);
        _log.Lines[0].ShouldBe("launchWait: not reopening 'Playnite.FullscreenApp.exe': GameRunning");
        _log.Lines[1].ShouldEndWith("an instance was already open: yes");
    }

    [Fact]
    public async Task NeverKillsPlayniteWhenItDoesNotCloseInTime()
    {
        var probe = new FakeProbe();
        var target = new FakeTarget(openBefore: true, true, false, false);

        await RunAsync(target, probe);

        probe.ShutdownRequests.ShouldBe(1);
        _log.Lines[0].ShouldBe("launchWait: not reopening 'Playnite.FullscreenApp.exe': it did not close within 15 s");
        _log.Lines[1].ShouldEndWith("an instance was already open: yes");
    }

    [Fact]
    public async Task KeepsTheOldWayWhenTheShutdownRequestFails()
    {
        var probe = new FakeProbe { ShutdownFailure = "boom" };
        var target = new FakeTarget(openBefore: true, true, false, false);

        await RunAsync(target, probe);

        _log.Lines[0].ShouldBe("launchWait: not reopening 'Playnite.FullscreenApp.exe': shutdown request failed (boom)");
    }

    // Addendum 10 (D-STREAM-NAO-PARA): desktop Playnite open, fullscreen not.
    [Fact]
    public async Task ReopensADesktopPlayniteAsAFullscreenChild()
    {
        var probe = new FakeProbe { Desktop = true, DesktopClosesAfterShutdown = true };
        var target = new FakeTarget(openBefore: false, true, false, false);

        await RunAsync(target, probe);

        probe.ShutdownRequests.ShouldBe(1);
        _log.Lines[0].ShouldStartWith("launchWait: reopening 'Playnite.FullscreenApp.exe': it closed in ");
        _log.Lines[1].ShouldBe("launchWait: started 'Playnite.FullscreenApp.exe'; an instance was already open: no");
    }

    [Fact]
    public async Task RecordsTheDesktopPlayniteBeforeClosingIt()
    {
        var probe = new FakeProbe { Desktop = true, DesktopClosesAfterShutdown = true };
        var target = new FakeTarget(openBefore: false, true, false, false);

        await RunAsync(target, probe);

        probe.MarkedBeforeShutdown.ShouldBeTrue();
    }

    [Fact]
    public async Task LeavesTheDesktopPlayniteOpenWhenItCannotBeRecorded()
    {
        // Without the record the app could not open it again at the end (P2).
        var probe = new FakeProbe { Desktop = true, MarkFailure = "IOException" };
        var target = new FakeTarget(openBefore: false, true, false, false);

        await RunAsync(target, probe);

        probe.ShutdownRequests.ShouldBe(0);
        _log.Lines[0].ShouldBe("launchWait: not reopening 'Playnite.FullscreenApp.exe': could not record desktop Playnite (IOException)");
    }

    [Fact]
    public async Task RecordsNothingWhenOnlyFullscreenPlayniteWasOpen()
    {
        var probe = new FakeProbe();
        var target = new FakeTarget(openBefore: true, true, false) { ClosesAfterShutdown = probe };

        await RunAsync(target, probe);

        probe.Marks.ShouldBe(0);
    }

    [Fact]
    public async Task WaitsForTheDesktopPlayniteToCloseTooBeforeReopening()
    {
        // Fullscreen is gone at once, desktop never: the gate must not start a copy that hands over again.
        var probe = new FakeProbe { Desktop = true };
        var target = new FakeTarget(openBefore: false, true, false, false);

        await RunAsync(target, probe);

        probe.ShutdownRequests.ShouldBe(1);
        _log.Lines[0].ShouldBe("launchWait: not reopening 'Playnite.FullscreenApp.exe': it did not close within 15 s");
    }

    [Fact]
    public async Task WritesNoReopenLineWhenNoPlayniteIsOpen()
    {
        var probe = new FakeProbe();
        var target = new FakeTarget(openBefore: false, true, false, false);

        await RunAsync(target, probe);

        _log.Lines[0].ShouldStartWith("launchWait: started ");
    }

    [Fact]
    public async Task ClearsPlaynitesSafeStartMarkerBeforeOpeningAClosedPlaynite()
    {
        var safeStart = new FakeSafeStart { Result = new SafeStartClearResult(1, null) };
        var target = new FakeTarget(openBefore: false, true, false);

        await RunAsync(target, safeStart: safeStart);

        safeStart.Clears.ShouldBe(1);
        safeStart.ClearedBeforeStart.ShouldBeTrue();
        _log.Lines[0].ShouldBe("launchWait: removed Playnite's safe-start marker before opening 'Playnite.FullscreenApp.exe'");
        _log.Lines[1].ShouldEndWith("an instance was already open: no");
    }

    [Fact]
    public async Task WritesNothingWhenThereWasNoMarker()
    {
        var safeStart = new FakeSafeStart();
        var target = new FakeTarget(openBefore: false, true, false);

        await RunAsync(target, safeStart: safeStart);

        safeStart.Clears.ShouldBe(1);
        _log.Lines[0].ShouldStartWith("launchWait: started ");
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task LeavesTheMarkerAloneWhileAPlayniteRuns(bool desktop, bool fullscreen)
    {
        var safeStart = new FakeSafeStart { Desktop = desktop };
        var target = new FakeTarget(openBefore: fullscreen, true, false);

        await RunAsync(target, safeStart: safeStart);

        safeStart.Clears.ShouldBe(0);
    }

    [Fact]
    public async Task ClearsTheMarkerAfterReopeningPlaynite()
    {
        var probe = new FakeProbe();
        var safeStart = new FakeSafeStart();
        var target = new FakeTarget(openBefore: true, true, false) { ClosesAfterShutdown = probe };

        await RunAsync(target, probe, safeStart);

        safeStart.Clears.ShouldBe(1);
    }

    [Fact]
    public async Task StillOpensPlayniteWhenTheMarkerCannotBeRemoved()
    {
        var safeStart = new FakeSafeStart { Result = new SafeStartClearResult(0, "UnauthorizedAccessException") };
        var target = new FakeTarget(openBefore: false, true, false);

        await RunAsync(target, safeStart: safeStart);

        _log.Lines[0].ShouldBe("launchWait: could not remove Playnite's safe-start marker (UnauthorizedAccessException)");
        _log.Lines[1].ShouldStartWith("launchWait: started ");
    }

    // Addendum 11 (D-MODO-JANELA-NAO-ENCERRA): the person switches to window mode during the stream.
    [Fact]
    public async Task EndsTheStreamWhenThePersonSwitchesToWindowMode()
    {
        var target = new FakeTarget(openBefore: false, true, false, false);
        var probe = new FakeProbe { TakesOverFrom = target, DesktopClosesAfterShutdown = true };

        await RunAsync(target, probe);

        probe.ShutdownRequests.ShouldBe(1);
        probe.Marks.ShouldBe(0); // Window mode was not open before: it stays closed (P2).
        _log.Lines[1].ShouldStartWith("launchWait: desktop Playnite took over from 'Playnite.FullscreenApp.exe'; it closed in ");
        _log.Lines[2].ShouldBe("launchWait: ending ('Playnite.FullscreenApp.exe'): closed");
    }

    [Fact]
    public async Task WaitsBrieflyForWindowModeToAppear()
    {
        var target = new FakeTarget(openBefore: false, true, false, false);
        var probe = new FakeProbe { TakesOverFrom = target, GapReadings = 4, DesktopClosesAfterShutdown = true };

        await RunAsync(target, probe);

        probe.ShutdownRequests.ShouldBe(1);
    }

    [Fact]
    public async Task EndsAsBeforeWhenWindowModeDoesNotAppear()
    {
        var target = new FakeTarget(openBefore: false, true, false, false);
        var probe = new FakeProbe();

        await RunAsync(target, probe);

        probe.ShutdownRequests.ShouldBe(0);
        _log.Lines.Count.ShouldBe(2);
        _log.Lines[1].ShouldBe("launchWait: ending ('Playnite.FullscreenApp.exe'): closed");
    }

    [Fact]
    public async Task LeavesWindowModeOpenWhileAGameRuns()
    {
        var target = new FakeTarget(openBefore: false, true, false, false);
        var probe = new FakeProbe { Game = true, TakesOverFrom = target };

        await RunAsync(target, probe);

        probe.ShutdownRequests.ShouldBe(0);
        _log.Lines[1].ShouldBe("launchWait: leaving desktop Playnite open after 'Playnite.FullscreenApp.exe' closed: GameRunning");
    }

    [Fact]
    public async Task NeverKillsWindowModeWhenItDoesNotCloseInTime()
    {
        var target = new FakeTarget(openBefore: false, true, false, false);
        var probe = new FakeProbe { TakesOverFrom = target };

        await RunAsync(target, probe);

        probe.ShutdownRequests.ShouldBe(1);
        _log.Lines[1].ShouldBe("launchWait: desktop Playnite took over from 'Playnite.FullscreenApp.exe'; it did not close within 15 s");
        _log.Lines[2].ShouldEndWith("closed");
    }

    [Fact]
    public async Task EndsAnywayWhenTheWindowModeShutdownRequestFails()
    {
        var target = new FakeTarget(openBefore: false, true, false, false);
        var probe = new FakeProbe { TakesOverFrom = target, ShutdownFailure = "boom" };

        await RunAsync(target, probe);

        _log.Lines[1].ShouldBe("launchWait: desktop Playnite took over from 'Playnite.FullscreenApp.exe'; shutdown request failed (boom)");
        _log.Lines[2].ShouldEndWith("closed");
    }

    // Addendum 12 (I43b): the app closed Playnite itself and says so.
    [Fact]
    public async Task EndsAtOnceWhenTheAppSaysPlayniteIsClosed()
    {
        var target = new FakeTarget(openBefore: false, true, true, false);
        DateTimeOffset started = _time.Now;

        await RunAsync(target, new FakeProbe(), release: new FakeRelease(_time, saysAfter: 2));

        target.Readings.ShouldBe(3);
        (_time.Now - started).ShouldBeLessThan(TimeSpan.FromSeconds(2));
        _log.Lines[^1].ShouldBe("launchWait: ending ('Playnite.FullscreenApp.exe'): closed by the app");
    }

    [Fact]
    public async Task KeepsWaitingWhenPlayniteIsOpenDespiteTheNotice()
    {
        var target = new FakeTarget(openBefore: false, true, true, true, true, false, false);

        await RunAsync(target, release: new FakeRelease(_time, saysAfter: 1));

        target.Readings.ShouldBe(6);
        _log.Lines[^1].ShouldEndWith("closed");
    }

    [Fact]
    public async Task KeepsWaitingWhenWindowModeIsOpenDespiteTheNotice()
    {
        var target = new FakeTarget(openBefore: false, true, false);
        var probe = new FakeProbe { TakesOverFrom = target };

        await RunAsync(target, probe, release: new FakeRelease(_time, saysAfter: 1));

        _log.Lines[^1].ShouldNotEndWith("closed by the app");
    }

    // Addendum 13 (CE3): Playnite is closed and the app asks who still holds the stream.
    [Fact]
    public async Task LeavesAfterTheLastProgramThatHoldsTheStream()
    {
        var group = new FakeGroup([5604, 27856], [27856], [27856], []);

        await RunAsync(OpenThenClosed(), new FakeProbe(), release: new FakeRelease(_time, saysAfter: 1, LaunchWaitNotice.LeaveLast), group: group);

        group.Written.ShouldBe(["5604,27856", "27856"]);
        group.Cleared.ShouldBeTrue();
        _log.Lines[^1].ShouldBe("launchWait: ending ('Playnite.FullscreenApp.exe'): closed by the app; nobody is left");
    }

    [Fact]
    public async Task LeavesAtOnceWhenNobodyHoldsTheStream()
    {
        var group = new FakeGroup(looks: [[]]);

        await RunAsync(OpenThenClosed(), new FakeProbe(), release: new FakeRelease(_time, saysAfter: 1, LaunchWaitNotice.LeaveLast), group: group);

        group.Written.ShouldBeEmpty();
        _log.Lines[^1].ShouldEndWith(": closed by the app");
    }

    [Fact]
    public async Task LeavesWhenTheAppGivesUpOnThePrograms()
    {
        var release = new FakeRelease(_time, saysAfter: 1, LaunchWaitNotice.LeaveLast) { ReleasesAfter = 5 };
        DateTimeOffset started = _time.Now;

        await RunAsync(OpenThenClosed(), new FakeProbe(), release: release, group: new FakeGroup([5604]));

        (_time.Now - started).ShouldBeLessThan(TimeSpan.FromSeconds(5));
        _log.Lines[^1].ShouldEndWith("closed by the app; programs still open: 1");
    }

    [Fact]
    public async Task DoesNotStayForeverWhenTheAppIsGone()
    {
        DateTimeOffset started = _time.Now;

        await RunAsync(OpenThenClosed(), new FakeProbe(), release: new FakeRelease(_time, saysAfter: 1, LaunchWaitNotice.LeaveLast), group: new FakeGroup([5604]));

        (_time.Now - started).ShouldBeInRange(LaunchWaitService.LeaveLastTimeout, LaunchWaitService.LeaveLastTimeout + TimeSpan.FromSeconds(1));
        _log.Lines[^1].ShouldEndWith("programs still open: 1");
    }

    [Theory]
    [InlineData(true, "; Windows did not say who is left")]
    [InlineData(false, "; the list of who is left could not be written")]
    public async Task LeavesAsBeforeWhenTheAppCannotBeTold(bool unknown, string reason)
    {
        var group = new FakeGroup([5604]) { Unknown = unknown, Writes = false };

        await RunAsync(OpenThenClosed(), new FakeProbe(), release: new FakeRelease(_time, saysAfter: 1, LaunchWaitNotice.LeaveLast), group: group);

        _log.Lines[^1].ShouldEndWith("closed by the app" + reason);
    }

    // Item 7 of addendum CE3 (ADR 0068): the person left by Playnite's own menu, and nobody told the gate.
    [Fact]
    public async Task PlayniteThatClosedByItselfIsToldToTheAppWhichClosesWhatIsLeft()
    {
        var release = new FakeRelease(_time) { AnswersTold = LaunchWaitNotice.LeaveLast };
        var group = new FakeGroup([5604, 27856], [5604, 27856], [27856], []);

        await RunAsync(OpenThenClosed(), new FakeProbe(), release: release, group: group);

        release.Told.ShouldBe(1);
        group.Written.ShouldBe(["5604,27856", "27856"]);
        group.Cleared.ShouldBeTrue();
        _log.Lines[^1].ShouldBe("launchWait: ending ('Playnite.FullscreenApp.exe'): closed; nobody is left");
    }

    [Fact]
    public async Task TheAppIsOnlyToldAfterTheSwitchOfModeHadItsTime()
    {
        var target = new FakeTarget(openBefore: false, true, false, false);
        var probe = new FakeProbe { TakesOverFrom = target, GapReadings = 4, DesktopClosesAfterShutdown = true };
        var release = new FakeRelease(_time) { AnswersTold = LaunchWaitNotice.LeaveLast, WhenTold = () => probe.ShutdownRequests.ShouldBe(1) };

        await RunAsync(target, probe, release: release, group: new FakeGroup([5604], [5604], []));

        release.Told.ShouldBe(1);
        _log.Lines[^1].ShouldEndWith("closed; nobody is left");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task WithNobodyLeftOrUnknownTheAppIsNotTold(bool unknown)
    {
        var release = new FakeRelease(_time) { AnswersTold = LaunchWaitNotice.LeaveLast };

        await RunAsync(OpenThenClosed(), new FakeProbe(), release: release, group: new FakeGroup(looks: [[]]) { Unknown = unknown });

        release.Told.ShouldBe(0);
        _log.Lines[^1].ShouldEndWith(": closed");
    }

    // The app is closed, its switch is off (it answers "leave now") or it hangs.
    [Theory]
    [InlineData(false, LaunchWaitNotice.None, 0)]
    [InlineData(true, LaunchWaitNotice.Release, 0.1)]
    [InlineData(true, LaunchWaitNotice.None, 5)]
    public async Task LeavesAsBeforeWhenTheAppDoesNotTakeIt(bool listening, LaunchWaitNotice answer, double seconds)
    {
        var release = new FakeRelease(_time) { Listening = listening, AnswersTold = answer };
        DateTimeOffset told = default;
        release.WhenTold = () => told = _time.Now;
        var group = new FakeGroup([5604]);

        await RunAsync(OpenThenClosed(), new FakeProbe(), release: release, group: group);

        (_time.Now - told).ShouldBe(TimeSpan.FromSeconds(seconds));
        group.Written.ShouldBeEmpty();
        _log.Lines[^1].ShouldEndWith(": closed; programs still open: 1");
    }

    [Fact]
    public async Task APlayniteThatNeverShowedUpIsNotToldToTheApp()
    {
        var release = new FakeRelease(_time);

        await RunAsync(new FakeTarget(openBefore: false), new FakeProbe(), release: release, group: new FakeGroup([5604]));

        release.Told.ShouldBe(0);
        _log.Lines[^1].ShouldEndWith("never appeared");
    }

    private static FakeTarget OpenThenClosed() => new(openBefore: false, true, false);

    /// <summary>Who is in the group at each look; the last look repeats.</summary>
    private sealed class FakeGroup(params int[][] looks) : IStreamGroupReport
    {
        private int _look;

        public bool Unknown { get; init; }

        public bool Writes { get; init; } = true;

        public List<string> Written { get; } = [];

        public bool Cleared { get; private set; }

        public IReadOnlyList<int>? Others() => Unknown ? null : looks[Math.Min(_look++, looks.Length - 1)];

        public bool Write(IReadOnlyList<int> ids)
        {
            Written.Add(string.Join(',', ids));
            return Writes;
        }

        public void Clear() => Cleared = true;
    }

    /// <summary>The app's notice arrives during the wait number <paramref name="saysAfter"/>; 0 is never.</summary>
    private sealed class FakeRelease(FakeTimeProvider time, int saysAfter = 0, LaunchWaitNotice notice = LaunchWaitNotice.Release) : ILaunchWaitRelease
    {
        private int _waits;
        private bool _answering;

        /// <summary>The app is there to hear the gate.</summary>
        public bool Listening { get; init; } = true;

        /// <summary>What the app says when the gate tells it that Playnite closed by itself.</summary>
        public LaunchWaitNotice AnswersTold { get; init; }

        public Action? WhenTold { get; set; }

        public int Told { get; private set; }

        public bool TellClosed()
        {
            WhenTold?.Invoke();
            Told += Listening ? 1 : 0;
            return _answering = Listening;
        }

        /// <summary>The wait during which the app says "leave now" after its first notice.</summary>
        public int? ReleasesAfter { get; init; }

        public Task<LaunchWaitNotice> WaitAsync(TimeSpan timeout, CancellationToken cancellationToken)
        {
            _waits++;
            LaunchWaitNotice said = _answering ? AnswersTold
                : _waits == saysAfter ? notice
                : _waits == ReleasesAfter ? LaunchWaitNotice.Release
                : LaunchWaitNotice.None;
            _answering = false;
            time.Now += said == LaunchWaitNotice.None ? timeout : TimeSpan.FromMilliseconds(100);
            return Task.FromResult(said);
        }
    }

    private Task RunAsync(
        FakeTarget target,
        IPlayniteRestartProbe? probe = null,
        FakeSafeStart? safeStart = null,
        ILaunchWaitRelease? release = null,
        IStreamGroupReport? group = null)
    {
        if (safeStart is not null)
        {
            safeStart.Target = target;
        }

        var service = new LaunchWaitService(target, _log, _time, (delay, _) =>
        {
            _time.Now += delay;
            return Task.CompletedTask;
        }, probe, safeStart, release, group);

        return service.RunAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>The first <see cref="IsRunning"/> call is the look taken before starting; the rest follow the script.</summary>
    private sealed class FakeTarget(bool openBefore, params bool[] readings) : ILaunchWaitTarget
    {
        private bool _started;

        public string Name => "Playnite.FullscreenApp.exe";

        public string? StartFailure { get; init; }

        /// <summary>Playnite quits once the probe got the shutdown request.</summary>
        public FakeProbe? ClosesAfterShutdown { get; init; }

        public int Readings { get; private set; }

        public bool Started => _started;

        /// <summary>Every scripted reading was taken: the program has closed.</summary>
        public bool Closed => _started && Readings >= readings.Length;

        public string? Start()
        {
            _started = StartFailure is null;
            return StartFailure;
        }

        public bool IsRunning()
        {
            if (!_started)
            {
                if (ClosesAfterShutdown is { ShutdownRequests: > 0 })
                {
                    return false;
                }

                return openBefore;
            }

            int index = Readings++;
            return index < readings.Length && readings[index];
        }
    }

    private sealed class RecordingLog : IDiagnosticLog
    {
        public List<string> Lines { get; } = [];

        public void Write(DiagnosticLevel level, string area, string message) => Lines.Add($"{area}: {message}");
    }

    private sealed class FakeProbe : IPlayniteRestartProbe
    {
        public bool Desktop { get; init; }

        /// <summary>Desktop Playnite quits once the shutdown request was sent.</summary>
        public bool DesktopClosesAfterShutdown { get; init; }

        public bool Game { get; init; }

        public string? ShutdownFailure { get; init; }

        public int ShutdownRequests { get; private set; }

        public string? MarkFailure { get; init; }

        public int Marks { get; private set; }

        public bool MarkedBeforeShutdown { get; private set; }

        public string? MarkDesktopClosed()
        {
            Marks++;
            MarkedBeforeShutdown = ShutdownRequests == 0;
            return MarkFailure;
        }

        /// <summary>Desktop Playnite shows up once this program has closed, as after a switch to window mode.</summary>
        public FakeTarget? TakesOverFrom { get; init; }

        /// <summary>How many looks, after the program closed, still find no desktop Playnite.</summary>
        public int GapReadings { get; init; }

        private int _gap;

        public bool DesktopOpen()
        {
            if (DesktopClosesAfterShutdown && ShutdownRequests > 0)
            {
                return false;
            }

            if (Desktop)
            {
                return true;
            }

            if (TakesOverFrom is not { Closed: true })
            {
                return false;
            }

            if (_gap < GapReadings)
            {
                _gap++;
                return false;
            }

            return true;
        }

        public bool GameRunning() => Game;

        public string? RequestShutdown()
        {
            ShutdownRequests++;
            return ShutdownFailure;
        }
    }

    private sealed class FakeSafeStart : IPlayniteSafeStart
    {
        public bool Desktop { get; init; }

        public SafeStartClearResult Result { get; init; } = new(0, null);

        public FakeTarget? Target { get; set; }

        public int Clears { get; private set; }

        public bool ClearedBeforeStart { get; private set; }

        public bool DesktopOpen() => Desktop;

        public SafeStartClearResult Clear()
        {
            Clears++;
            ClearedBeforeStart = Target is { Started: false };
            return Result;
        }
    }
}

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
        var probe = new FakeProbe { On = true };
        var target = new FakeTarget(openBefore: true, true, true, false, false) { ClosesAfterShutdown = probe };

        await RunAsync(target, probe);

        probe.ShutdownRequests.ShouldBe(1);
        _log.Lines[0].ShouldStartWith("launchWait: reopening 'Playnite.FullscreenApp.exe': it closed in ");
        _log.Lines[1].ShouldBe("launchWait: started 'Playnite.FullscreenApp.exe'; an instance was already open: no");
    }

    [Theory]
    [InlineData(false, false, false, "SwitchOff")]
    [InlineData(true, true, false, "DesktopOpen")]
    [InlineData(true, false, true, "GameRunning")]
    public async Task KeepsTheOldWayWhenAConditionFails(bool on, bool desktop, bool game, string reason)
    {
        var probe = new FakeProbe { On = on, Desktop = desktop, Game = game };
        var target = new FakeTarget(openBefore: true, true, false, false);

        await RunAsync(target, probe);

        probe.ShutdownRequests.ShouldBe(0);
        _log.Lines[0].ShouldBe($"launchWait: not reopening 'Playnite.FullscreenApp.exe': {reason}");
        _log.Lines[1].ShouldEndWith("an instance was already open: yes");
    }

    [Fact]
    public async Task NeverKillsPlayniteWhenItDoesNotCloseInTime()
    {
        var probe = new FakeProbe { On = true };
        var target = new FakeTarget(openBefore: true, true, false, false);

        await RunAsync(target, probe);

        probe.ShutdownRequests.ShouldBe(1);
        _log.Lines[0].ShouldBe("launchWait: not reopening 'Playnite.FullscreenApp.exe': it did not close within 15 s");
        _log.Lines[1].ShouldEndWith("an instance was already open: yes");
    }

    [Fact]
    public async Task KeepsTheOldWayWhenTheShutdownRequestFails()
    {
        var probe = new FakeProbe { On = true, ShutdownFailure = "boom" };
        var target = new FakeTarget(openBefore: true, true, false, false);

        await RunAsync(target, probe);

        _log.Lines[0].ShouldBe("launchWait: not reopening 'Playnite.FullscreenApp.exe': shutdown request failed (boom)");
    }

    private Task RunAsync(FakeTarget target, IPlayniteRestartProbe? probe = null)
    {
        var service = new LaunchWaitService(target, _log, _time, (delay, _) =>
        {
            _time.Now += delay;
            return Task.CompletedTask;
        }, probe);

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
        public bool On { get; init; }

        public bool Desktop { get; init; }

        public bool Game { get; init; }

        public string? ShutdownFailure { get; init; }

        public int ShutdownRequests { get; private set; }

        public bool SwitchOn() => On;

        public bool DesktopOpen() => Desktop;

        public bool GameRunning() => Game;

        public string? RequestShutdown()
        {
            ShutdownRequests++;
            return ShutdownFailure;
        }
    }
}

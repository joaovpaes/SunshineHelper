using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Monitoring;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Domain.Monitoring;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Infrastructure.Audio;
using SunshineHelper.Infrastructure.CloseGame;
using SunshineHelper.Infrastructure.Launcher;
using SunshineHelper.Infrastructure.Monitoring;
using SunshineHelper.Infrastructure.Playnite;
using SunshineHelper.Protocol;

namespace SunshineHelper.App.Services;

/// <summary>The work that stays on while the app is open, each piece in a loop of its own, and how it all ends.</summary>
internal sealed partial class AppHost
{
    private ControllerWatcher? _watcher;
    private CancellationTokenSource? _monitorStopping;
    private Task? _monitorTask;
    private Task? _watchdogTask;
    private Task? _silentLaunchersTask;
    private Task? _triggerWatchTask;
    private Task? _gamepadCheckTask;
    private Task? _controllerTask;
    private PlayniteAudioSessionWatcher? _audioWatcher;
    private IDisposable? _rescueWatch;
    private IDisposable? _playniteClosedWatch;

    /// <summary>The close-game service, set when the controller watcher starts. The overlay's
    /// "close window" shortcut uses it for games that run as administrator.</summary>
    public CloseGameService? CloseGame { get; private set; }

    /// <summary>Raised (on a background thread) when "Restore the PC" in Playnite's menu was answered (E12d); the tray
    /// tells the person.</summary>
    public event Action<PlayniteRescueResult>? PlayniteRescued;

    /// <summary>False until the user sets the Sunshine log path; the log reader (resume
    /// and plain disconnect) is off until then, the pipe works regardless.</summary>
    public bool LogMonitorRunning => _monitorTask is not null;

    /// <summary>Restores the environment by itself when Sunshine stops in the middle of a
    /// session (docs/adr/0013-sunshine-encerrado-restaura.md). Runs whether or not the log
    /// path is set: it only looks at the snapshot and the process list.</summary>
    private void StartWatchdog()
    {
        var watchdog = new SunshineProcessWatchdog(new SunshineProcessProbe(), _handler, _store, TimeProvider.System, _diagnosticLog);
        var token = _stopping.Token;
        _watchdogTask = SafeFire.RunLoopAsync(() => watchdog.RunAsync(SunshineProcessWatchdog.DefaultInterval, token), _diagnosticLog, "watchdog", "watch the Sunshine process");
    }

    /// <summary>The gate says when Playnite closed by itself and something else holds the stream (CE3). By an event of Windows: it costs
    /// nothing while nobody leaves (P13).</summary>
    private void StartPlayniteClosedWatch()
    {
        if (EndSession is not { } endSession)
        {
            return;
        }

        const string Area = "endSession";
        const string What = "close what was left after Playnite";
        var token = _stopping.Token;
        _playniteClosedWatch = LaunchWaitRelease.ListenForClosed(
            () => SafeFire.Run(() => endSession.FollowPlayniteAsync(token).Observe(_diagnosticLog, Area, What), _diagnosticLog, Area, What));
    }

    /// <summary>The delayed close of the launchers the app opened (E24), also for a close left over from a run that
    /// ended before it was due.</summary>
    private void StartSilentLaunchers(SilentLaunchersModule module)
    {
        var token = _stopping.Token;
        _silentLaunchersTask = SafeFire.RunLoopAsync(() => module.RunAsync(token), _diagnosticLog, "launcher", "close the launchers the app opened");
    }

    /// <summary>Started by the app once the tray is there to show the warning, not by
    /// <see cref="StartAsync"/>: the first check must not run before anyone is listening.</summary>
    public void StartTriggerWatch()
    {
        var token = _stopping.Token;
        _triggerWatchTask = SafeFire.RunLoopAsync(() => MissingTrigger.RunAsync(MissingTriggerWatch.DefaultInterval, token), _diagnosticLog, "trigger", "look for the Trigger");
        _gamepadCheckTask = SafeFire.RunLoopAsync(() => VirtualGamepad.RunAsync(VirtualGamepadCheck.DefaultInterval, token), _diagnosticLog, "gamepad", "check the virtual controller");
    }

    /// <summary>E12d: the request file of Playnite's menu item. Watched by a file system event; one look now drops a
    /// request left from before the app opened (too old to run).</summary>
    private void StartPlayniteRescue()
    {
        var request = new FilePlayniteRescueRequest();
        var service = new PlayniteRescueService(
            request,
            TimeProvider.System,
            _diagnosticLog,
            async ct => (await RestoreNowAsync(ct).ConfigureAwait(false)).Ok,
            result => PlayniteRescued?.Invoke(result));
        void Run() => Fire(service.HandleAsync(CancellationToken.None), "playnite", "menu restore");
        _rescueWatch = request.Watch(Run);
        Run();
    }

    /// <summary>Reads the controllers during a session and runs the action behind each combo
    /// the user turned on: opening the overlay (docs/adr/0015-overlay-pelo-controle.md) and closing the
    /// game in the foreground (docs/adr/0016-fechar-jogo-pelo-controle.md). Outside a session, or with
    /// no combo turned on, it does nothing but look once a second.</summary>
    private void StartControllerWatcher()
    {
        var watcher = new ControllerWatcher(GamepadReader, _store, Settings, TimeProvider.System, _diagnosticLog, new SnapshotActiveProfileSource(_store));
        _watcher = watcher;
        var closeGame = new CloseGameService(
            _gameWindows,
            new WindowsProcessController(),
            Settings,
            Status,
            Live,
            TimeProvider.System,
            _diagnosticLog,
            new WindowsElevatedGameCloser(),
            LeavingGame);
        CloseGame = closeGame;
        closeGame.StuckSettled += (process, result) =>
        {
            CloseGameAlert.ClosedLate(GameNames.Display(process), result);
            if (result is CloseGameResult.Closed or CloseGameResult.Forced)
            {
                PlayniteQuiet?.LauncherReturned();
            }
        };
        var token = _stopping.Token;

        // The watcher's loop must keep reading the controller while a game is being closed
        // (the wait for the game can take seconds), so the action runs on its own task; the
        // service lets only one round run at a time.
        watcher.ComboHoldStarted += (combo, slot) =>
        {
            if (string.Equals(combo.Id, ControllerSettings.CloseGameComboId, StringComparison.Ordinal))
            {
                // The program in front now is the one the round will be about.
                string? inFront = GetGameForeground().Process?.Name;
                CloseGameAlert.HoldStarted(inFront is null ? null : GameNames.Display(inFront), combo.Hold, combo.Buttons);
            }
            else if (string.Equals(combo.Id, ControllerSettings.OverlayComboId, StringComparison.Ordinal))
            {
                // PV2: the game is found while the combo is held; the opening only checks it (off the watcher's loop).
                Task.Run(() => GameTargets.Prepare(Settings.Current), CancellationToken.None).Observe(_diagnosticLog, "overlay", "find the game while the combo is held");
            }
        };
        watcher.ComboHoldCancelled += (combo, slot) =>
        {
            if (string.Equals(combo.Id, ControllerSettings.CloseGameComboId, StringComparison.Ordinal))
            {
                CloseGameAlert.HoldCancelled();
            }
            else if (string.Equals(combo.Id, ControllerSettings.OverlayComboId, StringComparison.Ordinal))
            {
                GameTargets.Forget();
            }
        };
        watcher.ComboFired += (combo, slot) =>
        {
            if (string.Equals(combo.Id, ControllerSettings.CloseGameComboId, StringComparison.Ordinal))
            {
                CloseGameAlert.HoldCompleted();
                Task.Run(() => RunCloseGameAsync(closeGame, token), CancellationToken.None).Observe(_diagnosticLog, "closeGame", "close game combo");
            }
            else if (string.Equals(combo.Id, ControllerSettings.OverlayComboId, StringComparison.Ordinal))
            {
                OverlayRequested?.Invoke();
            }
        };
        watcher.SessionEnded += closeGame.Reset;
        watcher.SessionEnded += CloseGameAlert.Reset;
        watcher.SessionEnded += () => Pause.ResumeAsync("the stream ended", CancellationToken.None).Observe(_diagnosticLog, "pause", "resume after the stream ended");

        _controllerTask = SafeFire.RunLoopAsync(() => watcher.RunAsync(token), _diagnosticLog, "controller", "read the controllers");
    }

    /// <summary>The person left the game by its own menu (CE1). Off the UI thread: it reads files and the process list.</summary>
    internal void FollowLeftGame(ProcessIdentity process)
    {
        if (CloseGame is { } closeGame)
        {
            Task.Run(() => closeGame.FollowLeftAsync(process, _stopping.Token), CancellationToken.None)
                .Observe(_diagnosticLog, "closeGame", "follow the game the person left");
        }
    }

    private async Task RunCloseGameAsync(CloseGameService closeGame, CancellationToken cancellationToken)
    {
        try
        {
            var outcome = await CloseGameRound.RunAsync(Pause, closeGame, cancellationToken).ConfigureAwait(false);
            CloseGameAlert.Completed(outcome with { ProcessName = outcome.ProcessName is null ? null : GameNames.Display(outcome.ProcessName) });
            if (outcome.Result == CloseGameResult.AwaitingConfirmation
                && await closeGame.WatchLateExitAsync(cancellationToken).ConfigureAwait(false) is { } late)
            {
                CloseGameAlert.ClosedLate(GameNames.Display(late));
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _diagnosticLog.Write(DiagnosticLevel.Error, "closeGame", DiagnosticEvents.CloseGameFailed, "failed: " + ex.Message);
            CloseGameAlert.Reset();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The app is shutting down.
        }
    }

    private void StartLogMonitor()
    {
        var current = Settings.Current;
        if (string.IsNullOrWhiteSpace(current.SunshineLogPath))
        {
            return;
        }

        LogLevel = SunshineLogLevelCheck.Evaluate(SunshineLogSampler.Read(current.SunshineLogPath));

        _monitorStopping = CancellationTokenSource.CreateLinkedTokenSource(_stopping.Token);
        var token = _monitorStopping.Token;

        var source = new SunshineLogFileSource(current.SunshineLogPath, current.Timing.LogPollIntervalMs);
        var monitor = new SunshineSessionMonitor(source, _handler, _store, Settings, _diagnosticLog);
        monitor.StreamEnded += CountStreamEnd;
        _monitorTask = SafeFire.RunLoopAsync(() => monitor.RunAsync(token), _diagnosticLog, "monitor", "read the Sunshine log");
    }

    private async Task StopLogMonitorAsync()
    {
        LogLevel = LogLevelVerdict.Unknown;
        if (_monitorStopping is null || _monitorTask is null)
        {
            return;
        }

        await _monitorStopping.CancelAsync().ConfigureAwait(false);
        await _monitorTask.ConfigureAwait(false);
        _monitorStopping.Dispose();
        _monitorStopping = null;
        _monitorTask = null;
    }

    /// <inheritdoc/>
    public Task ResumePausedGameAsync(CancellationToken cancellationToken) =>
        Pause.ResumeAsync("the app is going down", cancellationToken);

    /// <inheritdoc/>
    /// <remarks>Like "Restore now": the screen goes back and the launcher stays, because the
    /// stream may go on without the app. Waits up to the barrier ceiling; the crash guard's own
    /// budget is shorter and decides.</remarks>
    public Task RestoreSessionAsync(CancellationToken cancellationToken) =>
        _handler.HandleAsync(
            new TriggerRequest
            {
                Op = TriggerOp.SessionEnd,
                Reason = SessionEndReason.Disconnect,
                WaitMs = Settings.Current.Timing.BarrierCeilingMs,
            },
            cancellationToken);

    public async ValueTask DisposeAsync()
    {
        // A paused game must never outlive the app.
        await Pause.ResumeAsync("the app is closing", CancellationToken.None).ConfigureAwait(false);
        _playniteClosedWatch?.Dispose();
        await _stopping.CancelAsync().ConfigureAwait(false);
        await StopLogMonitorAsync().ConfigureAwait(false);
        if (_watchdogTask is not null)
        {
            await _watchdogTask.ConfigureAwait(false);
        }

        if (_silentLaunchersTask is not null)
        {
            await _silentLaunchersTask.ConfigureAwait(false);
        }

        if (_triggerWatchTask is not null)
        {
            await _triggerWatchTask.ConfigureAwait(false);
        }

        if (_gamepadCheckTask is not null)
        {
            await _gamepadCheckTask.ConfigureAwait(false);
        }

        if (_controllerTask is not null)
        {
            await _controllerTask.ConfigureAwait(false);
        }

        _desktopMode?.Dispose();
        await _pipeServer.DisposeAsync().ConfigureAwait(false);
        _handler.Dispose();
        Devices.Dispose();
        _updateGate.Dispose();
        Pause.Dispose();
        _audioWatcher?.Dispose();
        _rescueWatch?.Dispose();
        _stopping.Dispose();
    }
}

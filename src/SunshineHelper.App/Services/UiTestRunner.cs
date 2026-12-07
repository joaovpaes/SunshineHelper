using System.Diagnostics;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
using SunshineHelper.Infrastructure.Overlay;

namespace SunshineHelper.App.Services;

/// <summary>
/// The scenario of <c>--ui-test</c> (ROADMAP TA5a): a stream is on, a fake game is in front, and the
/// real overlay opens, takes the focus, freezes the game, closes with B and lets the game run again.
/// Runs on the UI thread (the overlay's timer lives there) and only ever waits with <c>Task.Delay</c>.
/// </summary>
internal static class UiTestRunner
{
    private static readonly TimeSpan _step = TimeSpan.FromSeconds(8);
    private static readonly TimeSpan _poll = TimeSpan.FromMilliseconds(100);

    public static async Task<UiTestReport> RunAsync(AppHost host, OverlayHost overlay, ScriptedGamepadReader pad, string gameExe)
    {
        var report = new UiTestReport();
        Process? game = null;
        try
        {
            // Pausing is off by default; the scenario turns it on in memory only (nothing is saved to
            // settings.json, which on a developer's PC is the user's own).
            var current = host.Settings.Current;
            host.Settings.Publish(current with { Controller = current.Controller with { Overlay = current.Controller.Overlay with { PauseGame = true } } });

            // A stream is on, and started before the game: the pause only touches games opened after it.
            var snapshot = SessionSnapshot.Create("ui-test", BootIdentity.Unknown, DateTimeOffset.Now.AddMinutes(-5), [], "ui-test", "UI test")
                .WithState(SessionState.Applied);
            await host.SnapshotStore.WriteAtomicAsync(SessionSnapshotSerializer.Serialize(snapshot), CancellationToken.None);
            var status = await host.Status.ReadAsync(CancellationToken.None);
            report.Add("stream-active", status.Kind == SessionStatusKind.Active, status.Kind.ToString());

            game = Process.Start(new ProcessStartInfo(gameExe) { UseShellExecute = false })
                ?? throw new InvalidOperationException("the fake game did not start");
            bool window = await WaitAsync(() =>
            {
                game.Refresh();
                return game.MainWindowHandle != 0;
            });
            report.Add("game-window", window, "pid " + game.Id);
            if (!window)
            {
                return report;
            }

            var focus = WindowsForegroundFocus.Focus(game.MainWindowHandle);
            bool gameInFront = await WaitAsync(() => WindowsForegroundFocus.GetForegroundProcessId() == game.Id);
            report.Add("game-in-front", gameInFront, focus.ToString());
            if (!gameInFront)
            {
                return report;
            }

            overlay.Open();
            report.Add("overlay-open", await WaitAsync(() => overlay.IsOpen), "");
            report.Add("overlay-has-focus", await WaitAsync(() => WindowsForegroundFocus.GetForegroundProcessId() == Environment.ProcessId), "");
            report.Add("game-frozen", await WaitAsync(() => host.Pause.IsPaused && AllThreadsSuspended(game)), "paused: " + host.Pause.IsPaused);

            // B on the home screen closes the overlay; the buttons are released afterwards, like a hand would.
            pad.Hold(GamepadButtons.B);
            await Task.Delay(TimeSpan.FromMilliseconds(250));
            pad.Release();
            report.Add("overlay-closed", await WaitAsync(() => !overlay.IsOpen), "");
            report.Add("game-running", await WaitAsync(() => !host.Pause.IsPaused && !AnyThreadSuspended(game)), "paused: " + host.Pause.IsPaused);
            report.Add("game-focus-back", await WaitAsync(() => WindowsForegroundFocus.GetForegroundProcessId() == game.Id), "");
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // The scenario's own edge: whatever broke is a finding, not a crash.
            report.Add("scenario", false, ex.GetType().Name + ": " + ex.Message);
        }
        finally
        {
            await CleanUpAsync(host, overlay, game);
        }

        return report;
    }

    private static async Task CleanUpAsync(AppHost host, OverlayHost overlay, Process? game)
    {
        overlay.Close();
        await host.Pause.ResumeAsync("ui test over", CancellationToken.None);
        if (game is { HasExited: false })
        {
            game.Kill();
        }

        game?.Dispose();
        await host.SnapshotStore.DeleteAsync(CancellationToken.None);
    }

    private static async Task<bool> WaitAsync(Func<bool> condition)
    {
        var until = Stopwatch.GetTimestamp() + (long)(_step.TotalSeconds * Stopwatch.Frequency);
        while (Stopwatch.GetTimestamp() < until)
        {
            if (condition())
            {
                return true;
            }

            await Task.Delay(_poll);
        }

        return condition();
    }

    private static bool AllThreadsSuspended(Process process) => Threads(process).All(t => t);

    private static bool AnyThreadSuspended(Process process) => Threads(process).Any(t => t);

    /// <summary>One flag per thread: true when it waits because it was suspended.</summary>
    private static List<bool> Threads(Process process)
    {
        process.Refresh();
        List<bool> suspended = [];
        foreach (ProcessThread thread in process.Threads)
        {
            suspended.Add(thread.ThreadState == System.Diagnostics.ThreadState.Wait && thread.WaitReason == ThreadWaitReason.Suspended);
        }

        return suspended.Count == 0 ? [false] : suspended;
    }
}

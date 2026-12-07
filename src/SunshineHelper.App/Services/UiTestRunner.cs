using System.Diagnostics;
using System.IO;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
using SunshineHelper.Infrastructure.Diagnostics;
using SunshineHelper.Infrastructure.Overlay;

namespace SunshineHelper.App.Services;

/// <summary>
/// The scenario of <c>--ui-test</c> (ROADMAP TA5a): a stream is on, a fake game is in front, and the
/// real overlay opens, takes the focus, freezes the game, closes with B and lets the game run again
/// (TA5a). Then it opens again and walks every screen with the controller, makes a package and marks
/// a problem (TA5b).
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
            host.Settings.Publish(current with
            {
                Controller = current.Controller with { Overlay = current.Controller.Overlay with { PauseGame = true } },
                Features = current.Features.With(FeatureCatalog.MarkProblemKey, true),
            });

            // A stream is on, and started before the game: the pause only touches games opened after it.
            var snapshot = SessionSnapshot.Create("ui-test", BootIdentity.Unknown, DateTimeOffset.Now.AddMinutes(-5), [], "ui-test", "UI test")
                .WithActive(new ActiveEnvironment { Environment = new DesiredEnvironment() })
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

            await WalkScreensAsync(overlay, pad, game, report);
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

    /// <summary>The second part (TA5b): opens the overlay again, goes into each screen with the D-pad and A,
    /// comes back with B, then runs the two actions that work from the menu without a question.</summary>
    private static async Task WalkScreensAsync(OverlayHost overlay, ScriptedGamepadReader pad, Process game, UiTestReport report)
    {
        overlay.Open();
        // Profiles and Adjust come once the session is read, a moment after the window shows.
        bool open = await WaitAsync(() => overlay.IsOpen && overlay.Probe is { Screen: OverlayScreen.Home, Selected: OverlayItem.Profiles });
        report.Add("overlay-reopen", open, "");
        if (!open)
        {
            return;
        }

        (OverlayItem Item, OverlayScreen Screen)[] screens =
        [
            (OverlayItem.Profiles, OverlayScreen.Profiles),
            (OverlayItem.Adjust, OverlayScreen.Adjust),
            (OverlayItem.Windows, OverlayScreen.Windows),
            (OverlayItem.Shortcuts, OverlayScreen.Shortcuts),
            (OverlayItem.Control, OverlayScreen.Control),
        ];
        foreach (var (item, screen) in screens)
        {
            string name = "screen-" + item.ToString().ToLowerInvariant();
            if (!await SelectAsync(overlay, pad, item))
            {
                report.Add(name, false, "row not reachable, on " + overlay.Probe.Selected);
                continue;
            }

            await TapAsync(pad, GamepadButtons.A);
            bool entered = await WaitAsync(() => overlay.Probe.Screen == screen);
            await TapAsync(pad, GamepadButtons.B);
            bool back = await WaitAsync(() => overlay.Probe.Screen == OverlayScreen.Home);
            report.Add(name, entered && back, entered ? "entered and back" : "stayed on " + overlay.Probe.Screen);
        }

        // The actions run in the background; the note under the list says how they ended.
        await RunActionAsync(overlay, pad, report, OverlayItem.Package, "action-package", TimeSpan.FromSeconds(60));
        string problems = FileProblemStore.DefaultFolder;
        int before = Directory.Exists(problems) ? Directory.GetDirectories(problems).Length : 0;
        await RunActionAsync(overlay, pad, report, OverlayItem.MarkProblem, "action-mark-problem", _step);
        int after = Directory.Exists(problems) ? Directory.GetDirectories(problems).Length : 0;
        report.Add("mark-problem-folder", after > before || after == FileProblemStore.MaxFolders, $"folders {before} -> {after}");

        await TapAsync(pad, GamepadButtons.B);
        report.Add("overlay-closed-2", await WaitAsync(() => !overlay.IsOpen), "");
        report.Add("game-running-2", await WaitAsync(() => !AnyThreadSuspended(game)), "");
    }

    private static async Task RunActionAsync(OverlayHost overlay, ScriptedGamepadReader pad, UiTestReport report, OverlayItem item, string name, TimeSpan limit)
    {
        if (!await SelectAsync(overlay, pad, item))
        {
            report.Add(name, false, "row not reachable, on " + overlay.Probe.Selected);
            return;
        }

        string? previous = overlay.Probe.Note;
        await TapAsync(pad, GamepadButtons.A);
        bool done = await WaitAsync(
            () => overlay.Probe is { NoteKind: OverlayNoteKind.Ok or OverlayNoteKind.Warn } p && p.Note != previous,
            limit);
        var result = overlay.Probe;
        report.Add(name, done && result.NoteKind == OverlayNoteKind.Ok, done ? result.NoteKind + ": " + result.Note : "no result in " + (int)limit.TotalSeconds + " s");
    }

    /// <summary>Moves along the home list (up or down, by the fixed order) until <paramref name="item"/> is the
    /// selected row. False when it never gets there, for example when the row is unavailable.</summary>
    private static async Task<bool> SelectAsync(OverlayHost overlay, ScriptedGamepadReader pad, OverlayItem item)
    {
        var order = OverlayModel.Items;
        for (int i = 0; i < order.Count + 1 && overlay.Probe.Selected != item; i++)
        {
            int from = overlay.Probe.Selected is { } current ? order.ToList().IndexOf(current) : 0;
            await TapAsync(pad, order.ToList().IndexOf(item) > from ? GamepadButtons.DPadDown : GamepadButtons.DPadUp);
        }

        return overlay.Probe.Selected == item;
    }

    /// <summary>One press like a thumb would: down for a moment, up, and a moment for the overlay's timer to see both.</summary>
    private static async Task TapAsync(ScriptedGamepadReader pad, GamepadButtons button)
    {
        pad.Hold(button);
        await Task.Delay(TimeSpan.FromMilliseconds(120));
        pad.Release();
        await Task.Delay(TimeSpan.FromMilliseconds(120));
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

    private static Task<bool> WaitAsync(Func<bool> condition) => WaitAsync(condition, _step);

    private static async Task<bool> WaitAsync(Func<bool> condition, TimeSpan limit)
    {
        var until = Stopwatch.GetTimestamp() + (long)(limit.TotalSeconds * Stopwatch.Frequency);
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

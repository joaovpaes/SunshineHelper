using System.Diagnostics;
using System.IO;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Infrastructure.Diagnostics;
using SunshineHelper.Infrastructure.Launcher;
using SunshineHelper.Infrastructure.Overlay;
using SunshineHelper.Infrastructure.Transitions;

namespace SunshineHelper.App.Services;

/// <summary>
/// The scenario of <c>--ui-test</c> (ROADMAP TA5a): a stream is on, a fake game is in front, and the
/// real overlay opens, takes the focus, freezes the game, closes with B and lets the game run again
/// (TA5a). Then it opens again and walks every screen with the controller, makes a package and marks
/// a problem (TA5b). Last it applies and saves a profile, checks the open-report line of the log (Q0) and
/// throws an error on the UI thread to see the app stand (M25) (TA5c). At the end it asks for the front past the window of
/// another program, as the curtain does (D-CORTINA-JANELA-NA-FRENTE).
/// The first opening is by the controller combo, and the later ones must meet the opening budget (UX3).
/// Runs on the UI thread (the overlay's timer lives there) and only ever waits with <c>Task.Delay</c>.
/// </summary>
internal static class UiTestRunner
{
    private static readonly TimeSpan _step = TimeSpan.FromSeconds(8);
    private static readonly TimeSpan _poll = TimeSpan.FromMilliseconds(100);
    private const string ProfileId = "ui-test";

    public static async Task<UiTestReport> RunAsync(AppHost host, OverlayHost overlay, ScriptedGamepadReader pad, string gameExe, UiTestStop stop)
    {
        var report = new UiTestReport();
        Process? game = null;
        bool leftFrozen = false;
        // Saving a profile writes settings.json, which on a developer's PC is the user's own: put back after.
        byte[]? settingsBackup = File.Exists(AppHost.SettingsPath) ? await File.ReadAllBytesAsync(AppHost.SettingsPath) : null;
        try
        {
            // The scenario changes the settings in memory only (nothing is saved to
            // settings.json, which on a developer's PC is the user's own).
            var current = host.Settings.Current;
            host.Settings.Publish(current with
            {
                Profiles = [TestProfile()],
                Controller = current.Controller with { Overlay = new OverlaySettings() },
                Features = current.Features.With(FeatureCatalog.MarkProblemKey, true),
            });

            // A stream is on, and started before the game: the pause only touches games opened after it.
            await WriteSnapshotAsync(host, new DesiredEnvironment());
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

            string? lastOpenReport = LastLogLine("open report:");
            // UX3: the combo held on the scripted controller, not a direct call, opens the overlay.
            pad.Hold(new OverlaySettings().Combo.ToMask());
            bool byCombo = await WaitAsync(() => overlay.IsOpen);
            pad.Release();
            report.Add("overlay-open", byCombo, "by the controller combo");
            report.Add("overlay-has-focus", await WaitAsync(() => WindowsForegroundFocus.GetForegroundProcessId() == Environment.ProcessId), "");
            report.Add("game-frozen", await WaitAsync(() => host.Pause.IsPaused && AllThreadsSuspended(game)), "paused: " + host.Pause.IsPaused);
            if (stop != UiTestStop.None)
            {
                // E48e: the stream stays on and the game frozen; the CI script checks the way back (P2).
                leftFrozen = true;
                report.Add("left-frozen", true, "pid " + game.Id);
                return report;
            }


            // Long enough for the 300 ms focus check of the open report (Q0) to see the overlay still open.
            await Task.Delay(TimeSpan.FromMilliseconds(700));

            // B on the home screen closes the overlay; the buttons are released afterwards, like a hand would.
            pad.Hold(GamepadButtons.B);
            await Task.Delay(TimeSpan.FromMilliseconds(250));
            pad.Release();
            report.Add("overlay-closed", await WaitAsync(() => !overlay.IsOpen), "");
            report.Add("game-running", await WaitAsync(() => !host.Pause.IsPaused && !AnyThreadSuspended(game)), "paused: " + host.Pause.IsPaused);
            report.Add("game-focus-back", await WaitAsync(() => WindowsForegroundFocus.GetForegroundProcessId() == game.Id), "");
            string? firstOpenReport = await CheckOpenReportAsync(lastOpenReport, report);

            await WalkScreensAsync(overlay, pad, game, report);
            await ApplyAndSaveProfileAsync(host, overlay, pad, game, report);
            await CheckOpenBudgetAsync(firstOpenReport, report);
            await CheckFrontPastAnotherWindowAsync(gameExe, game, report);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // The scenario's own edge: whatever broke is a finding, not a crash.
            report.Add("scenario", false, ex.GetType().Name + ": " + ex.Message);
        }
        finally
        {
            if (!leftFrozen)
            {
                await CleanUpAsync(host, overlay, game, settingsBackup);
            }
        }

        return report;
    }

    /// <summary>The curtain's request for the front, from the background and with the window of another program in front, as
    /// when a closed game leaves its error report open. The fake game stands for Playnite here.</summary>
    private static async Task CheckFrontPastAnotherWindowAsync(string gameExe, Process game, UiTestReport report)
    {
        using Process other = Process.Start(new ProcessStartInfo(gameExe) { UseShellExecute = false })
            ?? throw new InvalidOperationException("the second fake program did not start");
        try
        {
            await WaitAsync(() =>
            {
                other.Refresh();
                return other.MainWindowHandle != 0;
            });
            _ = WindowsForegroundFocus.Focus(other.MainWindowHandle);
            report.Add("other-window-in-front", await WaitAsync(() => WindowsForegroundFocus.GetForegroundProcessId() == other.Id), "pid " + other.Id);

            ProcessIdentity asked = new WindowsProcessController().FindByNames([game.ProcessName]).Single(found => found.Id == game.Id);
            bool answer = await new WindowsCurtainWindows().FocusAsync(asked);
            report.Add("front-past-other-window", await WaitAsync(() => WindowsForegroundFocus.GetForegroundProcessId() == game.Id), "answered " + answer);
        }
        finally
        {
            other.Kill();
        }
    }

    /// <summary>A profile that asks for nothing: applying it touches nothing on the PC, and saving into it only
    /// needs the session to say it runs with something else.</summary>
    private static ClientProfile TestProfile() => new()
    {
        Id = ProfileId,
        Name = "UI test",
        Display = new DisplayProfileSettings
        {
            Resolution = new ProfileValue<Resolution> { Mode = ProfileValueMode.Leave },
            Hdr = new ProfileValue<bool> { Mode = ProfileValueMode.Leave },
            FpsLimit = new ProfileValue<int> { Mode = ProfileValueMode.Leave },
        },
    };

    private static async Task WriteSnapshotAsync(AppHost host, DesiredEnvironment environment)
    {
        var snapshot = SessionSnapshot.Create("ui-test", BootIdentity.Unknown, DateTimeOffset.Now.AddMinutes(-5), [], "ui-test", "UI test")
            .WithActive(new ActiveEnvironment { ProfileId = ProfileId, Environment = environment })
            .WithState(SessionState.Applied);
        await host.SnapshotStore.WriteAtomicAsync(SessionSnapshotSerializer.Serialize(snapshot), CancellationToken.None);
    }

    /// <summary>The newest line of the log with this text, or null. The log is written in batches, so callers wait.</summary>
    private static string? LastLogLine(string text) =>
        DiagnosticFiles.ReadLastLines(FileDiagnosticLog.DefaultPath, 600)?.LastOrDefault(l => l.Contains(text, StringComparison.Ordinal));

    /// <summary>Q0: one line per opening, saying what the focus and the pause did.</summary>
    private static async Task<string?> CheckOpenReportAsync(string? before, UiTestReport report)
    {
        string? line = null;
        bool found = await WaitAsync(() =>
        {
            line = LastLogLine("open report:");
            return line is not null && line != before;
        });
        string fields = line is null ? "" : line[line.IndexOf("open report:", StringComparison.Ordinal)..];
        report.Add("open-report-line", found && fields.Contains("got-front=yes", StringComparison.Ordinal)
            && fields.Contains("pause=Paused", StringComparison.Ordinal), fields);
        return line;
    }

    /// <summary>UX3: the three openings after the first one (warm, as in the middle of a stream) stay
    /// under the budget. The first is only told: it also builds the window for the first time.</summary>
    private static async Task CheckOpenBudgetAsync(string? first, UiTestReport report)
    {
        string[] later = [];
        await WaitAsync(() =>
        {
            string[] lines = DiagnosticFiles.ReadLastLines(FileDiagnosticLog.DefaultPath, 600)?
                .Where(l => l.Contains("open report:", StringComparison.Ordinal)).ToArray() ?? [];
            later = first is null ? [] : lines[(Array.LastIndexOf(lines, first) + 1)..];
            return later.Length >= 3;
        });
        OverlayOpenTimes times = OverlayOpenBudget.Judge(later);
        OverlayOpenTimes cold = OverlayOpenBudget.Judge(first is null ? [] : [first]);
        report.Add("overlay-open-time", later.Length >= 3 && times.Within,
            $"median {times.MedianMs} ms of {later.Length} openings (limit {OverlayOpenBudget.LimitMs}); first {cold.MedianMs} ms");
    }

    /// <summary>The third part (TA5c): applies the profile from the Profiles screen, throws an error on the UI
    /// thread with the overlay open (M25: the app and the pause stand), then saves a change into the profile
    /// from the Adjust screen.</summary>
    private static async Task ApplyAndSaveProfileAsync(AppHost host, OverlayHost overlay, ScriptedGamepadReader pad, Process game, UiTestReport report)
    {
        overlay.Open();
        bool open = await WaitAsync(() => overlay.IsOpen && overlay.Probe.Screen == OverlayScreen.Home);
        report.Add("overlay-reopen-2", open, "");
        if (!open)
        {
            return;
        }

        report.Add("profiles-screen", await GoToTabAsync(overlay, pad, OverlayScreen.Profiles), "");
        string? previous = overlay.Probe.Note;
        await TapAsync(pad, GamepadButtons.A);
        bool applied = await WaitAsync(() => overlay.Probe is { NoteKind: OverlayNoteKind.Ok or OverlayNoteKind.Warn } p && p.Note != previous);
        report.Add("profile-apply", applied && overlay.Probe.NoteKind == OverlayNoteKind.Ok, applied ? overlay.Probe.NoteKind + ": " + overlay.Probe.Note : "no result");

        // M25: an error thrown on the UI thread is logged and survived; the overlay and the pause go on.
        string? lastCrash = LastLogLine("[" + CrashGuard.UiExceptionCode + "]");
        _ = System.Windows.Application.Current.Dispatcher.BeginInvoke(new Action(() => throw new InvalidOperationException("ui test (m25)")));
        bool logged = await WaitAsync(() => LastLogLine("[" + CrashGuard.UiExceptionCode + "]") is { } l && l != lastCrash);
        report.Add("crash-ui-logged", logged, "");
        report.Add("crash-ui-stands", overlay.IsOpen && host.Pause.IsPaused && AllThreadsSuspended(game), "");

        await TapAsync(pad, GamepadButtons.B);
        await TapAsync(pad, GamepadButtons.B);
        report.Add("overlay-closed-3", await WaitAsync(() => !overlay.IsOpen), "");
        report.Add("game-running-3", await WaitAsync(() => !host.Pause.IsPaused && !AnyThreadSuspended(game)), "");

        // The session now says it runs with a 60 FPS cap that the profile does not ask for: that is what "save" writes.
        await WriteSnapshotAsync(host, new DesiredEnvironment { FpsLimit = 60 });
        overlay.Open();
        bool reopened = await WaitAsync(() => overlay.IsOpen && overlay.Probe.Screen == OverlayScreen.Home);
        report.Add("overlay-reopen-3", reopened, "");
        if (!reopened || !await GoToTabAsync(overlay, pad, OverlayScreen.Adjust))
        {
            report.Add("adjust-screen", false, "tab not reachable, on " + overlay.Probe.Screen);
            return;
        }

        report.Add("adjust-screen", true, "");
        previous = overlay.Probe.Note;
        await TapAsync(pad, GamepadButtons.X);
        await TapAsync(pad, GamepadButtons.A);
        bool saved = await WaitAsync(() => overlay.Probe is { NoteKind: OverlayNoteKind.Ok or OverlayNoteKind.Warn } p && p.Note != previous);
        report.Add("profile-save", saved && overlay.Probe.NoteKind == OverlayNoteKind.Ok, saved ? overlay.Probe.NoteKind + ": " + overlay.Probe.Note : "no result");

        var stored = host.Settings.Current.Profiles.FirstOrDefault(p => p.Id == ProfileId)?.Display.FpsLimit;
        bool inMemory = stored is { Mode: ProfileValueMode.Fixed, FixedValue: 60 };
        bool onDisk = File.Exists(AppHost.SettingsPath) && (await File.ReadAllTextAsync(AppHost.SettingsPath)).Contains("\"" + ProfileId + "\"", StringComparison.Ordinal);
        report.Add("profile-saved-value", inMemory && onDisk, $"in memory {inMemory}, on disk {onDisk}");

        overlay.Close();
    }

    /// <summary>The second part (TA5b): opens the overlay again, goes into each screen with the D-pad and A,
    /// comes back with B, then runs the two actions that work from the menu without a question.</summary>
    private static async Task WalkScreensAsync(OverlayHost overlay, ScriptedGamepadReader pad, Process game, UiTestReport report)
    {
        overlay.Open();
        // Profiles and Adjust come once the session is read, a moment after the window shows.
        bool open = await WaitAsync(() => overlay.IsOpen && overlay.Probe.Screen == OverlayScreen.Home);
        report.Add("overlay-reopen", open, "");
        if (!open)
        {
            return;
        }

        OverlayScreen[] screens =
        [
            OverlayScreen.Profiles,
            OverlayScreen.Adjust,
            OverlayScreen.Windows,
            OverlayScreen.Shortcuts,
            OverlayScreen.Control,
        ];
        foreach (var screen in screens)
        {
            string name = "screen-" + screen.ToString().ToLowerInvariant();
            bool entered = await GoToTabAsync(overlay, pad, screen);
            await TapAsync(pad, GamepadButtons.B);
            bool back = await WaitAsync(() => overlay.Probe.Screen == OverlayScreen.Home);
            report.Add(name, entered && back, entered ? "entered and back" : "stayed on " + overlay.Probe.Screen);
        }

        // The actions run in the background; the note under the list says how they ended.
        if (await GoToTabAsync(overlay, pad, OverlayScreen.Problem))
        {
            await RunActionAsync(overlay, pad, report, OverlayItem.Package, "action-package", TimeSpan.FromSeconds(60));
        }
        else
        {
            report.Add("action-package", false, "tab not reachable, on " + overlay.Probe.Screen);
        }

        string problems = FileProblemStore.DefaultFolder;
        int before = Directory.Exists(problems) ? Directory.GetDirectories(problems).Length : 0;
        await RunProblemTabAsync(overlay, pad, report);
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

    /// <summary>The Problem tab: goes there with RB and presses A; the note says how it ended.</summary>
    private static async Task RunProblemTabAsync(OverlayHost overlay, ScriptedGamepadReader pad, UiTestReport report)
    {
        if (!await GoToTabAsync(overlay, pad, OverlayScreen.Problem))
        {
            report.Add("action-mark-problem", false, "tab not reachable, on " + overlay.Probe.Screen);
            return;
        }

        if (!await SelectAsync(overlay, pad, OverlayItem.MarkProblem))
        {
            report.Add("action-mark-problem", false, "row not reachable, on " + overlay.Probe.Selected);
            return;
        }

        string? previous = overlay.Probe.Note;
        await TapAsync(pad, GamepadButtons.A);
        bool done = await WaitAsync(() => overlay.Probe is { NoteKind: OverlayNoteKind.Ok or OverlayNoteKind.Warn } p && p.Note != previous, _step);
        var result = overlay.Probe;
        report.Add("action-mark-problem", done && result.NoteKind == OverlayNoteKind.Ok, done ? result.NoteKind + ": " + result.Note : "no result");
        await TapAsync(pad, GamepadButtons.B);
        await WaitAsync(() => overlay.Probe.Screen == OverlayScreen.Home);
    }

    /// <summary>Goes to a tab like a thumb would: LB back to Início, then RB until the tab shows. The tabs
    /// that need the session come a moment after the window, so it tries a few times.</summary>
    private static async Task<bool> GoToTabAsync(OverlayHost overlay, ScriptedGamepadReader pad, OverlayScreen target)
    {
        for (int attempt = 0; attempt < 4; attempt++)
        {
            for (int i = 0; i < OverlayModel.Tabs.Count && overlay.Probe.Screen != OverlayScreen.Home; i++)
            {
                await TapAsync(pad, GamepadButtons.LeftShoulder);
            }

            for (int i = 0; i < OverlayModel.Tabs.Count && overlay.Probe.Screen != target; i++)
            {
                await TapAsync(pad, GamepadButtons.RightShoulder);
            }

            if (overlay.Probe.Screen == target)
            {
                return true;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(300));
        }

        return false;
    }

    /// <summary>Moves along the list of the screen on show (up or down, by the fixed order) until <paramref name="item"/> is the
    /// selected row. False when it never gets there, for example when the row is unavailable.</summary>
    private static async Task<bool> SelectAsync(OverlayHost overlay, ScriptedGamepadReader pad, OverlayItem item)
    {
        var order = OverlayModel.ItemsOf(overlay.Probe.Screen);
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

    private static async Task CleanUpAsync(AppHost host, OverlayHost overlay, Process? game, byte[]? settingsBackup)
    {
        overlay.Close();
        await host.Pause.ResumeAsync("ui test over", CancellationToken.None);
        if (game is { HasExited: false })
        {
            game.Kill();
        }

        game?.Dispose();
        await host.SnapshotStore.DeleteAsync(CancellationToken.None);

        try
        {
            if (settingsBackup is not null)
            {
                await File.WriteAllBytesAsync(AppHost.SettingsPath, settingsBackup);
            }
            else if (File.Exists(AppHost.SettingsPath))
            {
                File.Delete(AppHost.SettingsPath);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            host.Log(DiagnosticLevel.Warning, "uitest", "could not put settings.json back: " + ex.Message);
        }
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

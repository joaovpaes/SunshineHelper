using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using SunshineHelper.App.Services;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Infrastructure.Diagnostics;
using SunshineHelper.Infrastructure.Startup;

// "Application" is qualified below because this project transitively references
// SunshineHelper.Application (via Infrastructure), and C# resolves an unqualified
// name against an enclosing namespace (here, a sibling "SunshineHelper.Application"
// namespace) before it considers types brought in by a `using` directive.
namespace SunshineHelper.App;

// The mutex and the tray icon live exactly as long as the process and are released in
// OnExit; an Application subclass is not something anyone disposes.
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Released in OnExit.")]
public partial class App : System.Windows.Application
{
    // One copy only: a second would fail to open the pipe and fight over the snapshot.
    private const string SingleInstanceName = @"Local\SunshineHelper.SingleInstance";

    // Enough to put the screen back (HDR plus resolution take a few seconds), short enough that
    // a stuck module cannot keep a dying process around. The next start covers the rest.
    private static readonly TimeSpan _crashRecoveryBudget = TimeSpan.FromSeconds(10);

    // Long enough to read the notification before the icon, and with it the notice, goes away.
    private static readonly TimeSpan _startupFailureNoticeTime = TimeSpan.FromSeconds(10);

    // Made before anything else, so the safety net can write even when the start fails.
    private readonly FileDiagnosticLog _log = new(FileDiagnosticLog.DefaultPath);
    private readonly CrashGuard _crashGuard;

    private Mutex? _singleInstance;
    private ThemeManager? _theme;
    private LocalizationManager? _localization;
    private AppHost? _host;
    private TrayIcon? _tray;
    private readonly DispatcherTimer _trayStateTimer = new() { Interval = TimeSpan.FromSeconds(2) };
    private bool _trayStateReading;
    private MainWindow? _window;
    private OverlayHost? _overlay;
    private CloseGameAlertHost? _closeAlert;
    private ControllerWaitHost? _controllerWait;
    private CurtainHost? _curtain;
    private SessionBackdropHost? _backdrop;
    private DesktopModeCardHost? _desktopCard;

    /// <summary>True once the user chose Exit; until then closing the window only hides it.</summary>
    internal bool IsExiting { get; private set; }

    public App()
    {
        // The safety net for exceptions nobody handled (M25). These live as long as the process.
        _crashGuard = new CrashGuard(_log, TimeProvider.System, _crashRecoveryBudget);
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        AppDomain.CurrentDomain.UnhandledException += OnFatalException;
    }

    [SuppressMessage("Usage", "VSTHRD100:Avoid async void methods", Justification = "WPF sets the signature; nothing gets past the catch.")]
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            await StartAsync(e);
        }
        catch (Exception ex)
        {
            // The edge of the app: whatever failed, the user hears about it and the app closes clean.
            await FailStartupAsync(ex);
        }
    }

    private async Task StartAsync(StartupEventArgs e)
    {
        // A one-shot command line: no mutex (works while the app runs), no window, no tray.
        if (DiagnoseRequest.IsRequested(e.Args))
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            Shutdown(await DiagnoseCommand.RunAsync(e.Args, CancellationToken.None));
            return;
        }

        // The window is only hidden when closed; the tray's Exit is the one way out.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        _singleInstance = new Mutex(initiallyOwned: true, SingleInstanceName, out bool createdNew);
        if (!createdNew)
        {
            _singleInstance.Dispose();
            _singleInstance = null;
            Shutdown();
            return;
        }

        _theme = new ThemeManager(new DictionarySlot(Resources));
        _theme.Apply();

        _localization = new LocalizationManager(new DictionarySlot(Resources));
        _localization.Apply();

        // Windows switching between light and dark while the app is open.
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

        // TA5: with --ui-test <fake game> the controller is a script and the app drives its own overlay.
        string? uiTestGame = UiTestRequest.Parse(e.Args);
        var uiTestPad = uiTestGame is null ? null : new ScriptedGamepadReader();
        _backdrop = new SessionBackdropHost(Dispatcher);
        _host = await AppHost.StartAsync(_log, CancellationToken.None, uiTestPad, _backdrop);
        _crashGuard.SetRecoveryTarget(_host);
        // Settings are loaded by now: the saved language wins over Windows' own.
        ApplyLanguage(_host.Settings.Current.Language);
        ApplyTheme(_host.Settings.Current.Theme);
        _tray = new TrayIcon(ShowMainWindow, CreatePackageFromTray, MarkProblemFromTray, () => _host?.MarkProblemEnabled == true, ExitApp);
        _host.MissingTrigger.Disappeared += () => Post(
            "tray", "warn that the trigger is missing", () => _tray?.ShowWarning("Trigger.Missing.Title", "Trigger.Missing.Text"));
        _host.VirtualGamepad.ProblemFound += () => Post(
            "tray", "warn about the virtual controller", () => _tray?.ShowWarning("Gamepad.Problem.Title", "Gamepad.Problem.Text"));
        _host.PlayniteRescued += result => Post("tray", "answer Playnite's rescue", () => ShowPlayniteRescue(result));
        _host.StartTriggerWatch();
        StartTrayStateTimer();

        // The combo fires on a background thread; the window must open on this one.
        var overlay = new OverlayHost(_host);
        _overlay = overlay;
        overlay.PackageCreated += package => _window?.ShowPackage(package);
        _host.OverlayRequested += () => Post("overlay", "open", overlay.Open);
        _host.StreamApplied += _ => Post("overlay", "start the warm-up", () => _host?.Fire(overlay.WarmUpAsync(), "overlay", "warm up the window"));
        WireCrashTest(CrashTestModes.Parse(e.Args), _host);
        _closeAlert = new CloseGameAlertHost(_host.CloseGameAlert, _host.Live, _log, Dispatcher);
        if (uiTestGame is null)
        {
            _curtain = new CurtainHost(_host, Dispatcher, () => _tray?.ShowWarning("Curtain.Timeout.Title", "Curtain.Timeout.Text"));
        }

        _controllerWait = new ControllerWaitHost(_host, Dispatcher);
        _desktopCard = _host.StartDesktopMode(Dispatcher);

        KeepStartupEntryCurrent();

        _window = new MainWindow(_host);

        // Started by Windows at sign-in (--minimized): stay in the tray. The tray's Open and
        // a double click on its icon show the window later.
        if (!WindowsStartupRegistration.IsMinimizedLaunch(e.Args))
        {
            _window.Show();
        }

        if (uiTestGame is not null && uiTestPad is not null)
        {
            _host.Fire(RunUiTestAsync(overlay, uiTestPad, uiTestGame, UiTestRequest.ParseStop(e.Args)), "uitest", "ui test");
        }

        // PF3: the CI starts the app idle and asks it to measure itself, then close.
        if (PerfSmokeRequest.Parse(e.Args) is { } perfDuration)
        {
            _host.Fire(RunPerfSmokeAsync(perfDuration), "perf", "perf smoke test");
        }
    }

    /// <summary>The overlay scenario (<c>--ui-test</c>, TA5): writes <c>diagnosticos\ui-test.json</c> and
    /// exits 0 (every step held) or 1. With <c>--ui-test-stop</c> (E48e) it leaves the game frozen and
    /// either waits to be killed (hold), goes down the fatal way (fatal) or leaves like the tray's Exit (exit).</summary>
    private async Task RunUiTestAsync(OverlayHost overlay, ScriptedGamepadReader pad, string gameExe, UiTestStop stop)
    {
        UiTestReport report = _host is { } host
            ? await UiTestRunner.RunAsync(host, overlay, pad, gameExe, stop)
            : new UiTestReport();
        Directory.CreateDirectory(DiagnosticPackageFiles.DefaultFolder);
        await File.WriteAllTextAsync(Path.Combine(DiagnosticPackageFiles.DefaultFolder, "ui-test.json"), report.ToJson());
        _host?.Log(report.Passed ? DiagnosticLevel.Info : DiagnosticLevel.Warning, "uitest", "ui test: " + report.ToJson());
        if (report.Passed && stop == UiTestStop.Hold)
        {
            return;
        }

        if (report.Passed && stop == UiTestStop.Fatal)
        {
            // Like --crash-test fatal: a thread of its own, so the process goes down the unhandled way.
            new Thread(() => throw new InvalidOperationException("ui test (fatal)")) { IsBackground = true }.Start();
            return;
        }

        if (report.Passed && stop == UiTestStop.Exit)
        {
            // E48f: the tray's Exit itself, with the overlay open and the game frozen.
            ExitApp();
            return;
        }

        IsExiting = true;
        Shutdown(report.Passed ? 0 : 1);
    }

    /// <summary>The smoke test of the idle budget (<c>--perf-smoke</c>, ADR 0043): writes the
    /// verdict to <c>diagnosticos\perf-smoke.json</c> and exits 0 (inside the budget) or 1.</summary>
    private async Task RunPerfSmokeAsync(TimeSpan duration)
    {
        // Cycles, not the 15.6 ms timer: an idle app is too small for it (D-CI-CONSUMO-LIMITE).
        var cycles = ProcessCycleClock.Calibrate();
        PerfSmokeResult result = await PerfSmokeRunner.RunAsync(
            cycles.Read,
            Task.Delay,
            TimeProvider.System,
            Environment.ProcessorCount,
            duration,
            CancellationToken.None);

        Directory.CreateDirectory(DiagnosticPackageFiles.DefaultFolder);
        await File.WriteAllTextAsync(Path.Combine(DiagnosticPackageFiles.DefaultFolder, "perf-smoke.json"), result.ToJson());
        _host?.Log(result.Passed ? DiagnosticLevel.Info : DiagnosticLevel.Warning, "perf", "perf smoke: " + result.ToJson());
        IsExiting = true;
        Shutdown(result.Passed ? 0 : 1);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // A static event: left subscribed, it would keep this object alive.
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;

        // From here on the host is going away; a crash now is left to the next start.
        _crashGuard.SetRecoveryTarget(null);

        _overlay?.Close();
        _closeAlert?.Close();
        _controllerWait?.Close();
        _curtain?.Dispose();
        _backdrop?.Dispose();
        _desktopCard?.Close();
        _trayStateTimer.Stop();
        _tray?.Dispose();

        // Stops the pipe and the log reader. Blocking is safe: nothing in the host
        // awaits back onto this thread.
        _host?.DisposeAsync().AsTask().GetAwaiter().GetResult();

        if (_singleInstance is not null)
        {
            _singleInstance.ReleaseMutex();
            _singleInstance.Dispose();
        }

        // Last: everything above may still log; this writes the queue and ends the log thread.
        _log.Dispose();

        base.OnExit(e);
    }

    /// <summary>Switches the UI language live; null follows Windows.</summary>
    internal void ApplyLanguage(string? preference) => _localization?.Apply(preference);

    internal void ApplyTheme(string? preference) => _theme?.Apply(preference);

    /// <summary>If "start with Windows" is on and the app was moved, points the entry at this copy.
    /// A failure here must never keep the app from opening.</summary>
    private static void KeepStartupEntryCurrent()
    {
        string? exePath = Environment.ProcessPath;
        if (exePath is null)
        {
            return;
        }

        try
        {
            new WindowsStartupRegistration().RefreshIfStale(exePath);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            // Left as it was; the Geral page shows the state and lets the user retry.
        }
    }

    /// <summary>Does it on the UI thread, for an event raised on another one; a failure goes to the log.</summary>
    private void Post(string area, string what, Action action) => Dispatcher.InvokeAsync(action).Task.Observe(_log, area, what);

    private void ShowMainWindow()
    {
        if (_window is null)
        {
            return;
        }

        _window.Show();
        _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    /// <summary>E12d: the answer to "Restore the PC" in Playnite's menu, as a tray notice.</summary>
    private void ShowPlayniteRescue(PlayniteRescueResult result)
    {
        if (result == PlayniteRescueResult.Restored)
        {
            _tray?.ShowInfo("PlayniteRescue.Title", "PlayniteRescue.Restored");
        }
        else if (result == PlayniteRescueResult.Failed)
        {
            _tray?.ShowWarning("PlayniteRescue.Title", "PlayniteRescue.Failed");
        }
    }

    private void CreatePackageFromTray()
    {
        ShowMainWindow();
        _window?.CreatePackageFromTray();
    }

    /// <summary>"Mark problem" from the tray (T3b): the mark is made off the UI thread and the result
    /// comes back as a Windows notification.</summary>
    private void MarkProblemFromTray() => MarkProblemFromTrayAsync().Observe(_log, "problem", "mark from the tray");

    private async Task MarkProblemFromTrayAsync()
    {
        if (_host is not { } host)
        {
            return;
        }

        try
        {
            var mark = await Task.Run(() => host.MarkProblem(ProblemOrigin.Tray));
            _tray?.ShowInfo(
                mark.Saved ? "Problem.Marked.Title" : "Problem.Failed.Title",
                mark.Saved ? "Problem.Marked.Text" : "Problem.Failed.Text");
        }
        catch (Exception ex)
        {
            // The edge of a UI handler: the mark never throws by contract, but this one must not take the app down.
            host.Log(DiagnosticLevel.Warning, "problem", "mark from the tray failed: " + ex.GetType().Name);
        }
    }

    private void ExitApp()
    {
        IsExiting = true;
        Shutdown();
    }

    /// <summary>Logs why, warns in the tray, stops what had started and closes after a short
    /// notice. OnExit releases the rest.</summary>
    private async Task FailStartupAsync(Exception exception)
    {
        _crashGuard.OnStartupFailed(exception);
        _crashGuard.SetRecoveryTarget(null);

        // Stopped now, not in OnExit: the pipe must not take a session while the notice shows.
        if (_host is { } host)
        {
            _host = null;
            try
            {
                await host.DisposeAsync();
            }
            catch (Exception ex)
            {
                _crashGuard.OnStartupFailed(ex);
            }
        }

        try
        {
            _tray ??= new TrayIcon(() => { }, () => { }, () => { }, () => false, ExitApp);
            _tray.ShowWarning("Crash.Startup.Title", "Crash.Startup.Text");
            await Task.Delay(_startupFailureNoticeTime);
        }
        finally
        {
            // Even with no notice, the app never stays open half-started.
            Shutdown(1);
        }
    }

    /// <summary>An exception on the UI thread: the app and the stream go on, unless the UI keeps
    /// failing; then the process goes down and <see cref="OnFatalException"/> puts the PC back.</summary>
    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        if (_crashGuard.OnUiException(e.Exception) == CrashAction.Fatal)
        {
            return;
        }

        e.Handled = true;
        _tray?.ShowWarning("Crash.Ui.Title", "Crash.Ui.Text");
    }

    /// <summary>The deliberate crash of the PC test (<c>--crash-test</c>), fired by the overlay
    /// combo so it happens mid-stream. Nothing at all without the flag.</summary>
    private void WireCrashTest(CrashTestMode mode, AppHost host)
    {
        if (mode == CrashTestMode.None)
        {
            return;
        }

        host.Log(DiagnosticLevel.Warning, CrashGuard.Area, "crash test on: " + mode);
        // Not through Post: this error has to reach the crash guard.
        host.OverlayRequested += mode == CrashTestMode.Ui
            ? () => _ = Dispatcher.BeginInvoke(() => throw new InvalidOperationException("crash test (ui)"))
            : () => new Thread(() =>
            {
                // Time for the overlay to open and freeze the game first.
                Thread.Sleep(TimeSpan.FromSeconds(3));
                throw new InvalidOperationException("crash test (fatal)");
            })
            { IsBackground = true }.Start();
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        _crashGuard.OnUnobservedTaskException(e.Exception);
        e.SetObserved();
    }

    /// <summary>The process ends as soon as this returns, so waiting here is the only way to put
    /// the PC back first. On the thread pool: nothing in the host needs the crashing thread, and
    /// the guard never throws and never waits past its budget.</summary>
    private void OnFatalException(object sender, UnhandledExceptionEventArgs e)
    {
        Task.Run(() => _crashGuard.OnFatalAsync(e.ExceptionObject as Exception)).GetAwaiter().GetResult();

        // The process ends as soon as this returns: what the guard just logged must reach the disk.
        _log.Flush();
    }

    /// <summary>The tray icon follows the session (ADR 0060): one small read of the snapshot every 2 s,
    /// independent of the main window; the icon only changes when the state does.</summary>
    private void StartTrayStateTimer()
    {
        _trayStateTimer.Tick += (_, _) => RefreshTrayStateAsync().Observe(_log, "ui", "RefreshTrayState");
        _trayStateTimer.Start();
    }

    private async Task RefreshTrayStateAsync()
    {
        if (_trayStateReading || _host is null || _tray is null)
        {
            return;
        }

        _trayStateReading = true;
        try
        {
            var status = await _host.Status.ReadAsync(CancellationToken.None);
            bool warnings = _host.MissingTrigger.Missing.Count > 0
                || _host.VirtualGamepad.Current.Problems != VirtualGamepadProblems.None
                || _host.StartupProblems.Count > 0;
            _tray?.SetState(TrayStates.From(status, warnings));
        }
        finally
        {
            _trayStateReading = false;
        }
    }

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category == UserPreferenceCategory.General)
        {
            // Raised on a system thread, not the UI thread.
            Dispatcher.Invoke(() => _theme?.Apply());
        }
    }
}

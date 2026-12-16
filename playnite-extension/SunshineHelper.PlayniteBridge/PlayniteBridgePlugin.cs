using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using Playnite.SDK;
using Playnite.SDK.Events;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;

namespace SunshineHelper.PlayniteBridge;

/// <summary>
/// The Playnite side of the bridge (docs/adr/0035-extensao-do-playnite-em-csharp.md): a thin shell that hands each event
/// to <see cref="Bridge"/>. It runs on Playnite's own thread, so every handler swallows and logs any error.
/// </summary>
public sealed class PlayniteBridgePlugin : GenericPlugin
{
    private static readonly ILogger _log = LogManager.GetLogger();

    private const string RescueSwitchKey = "playnite.rescueMenu";
    private const string StickShieldKey = "playnite.holdStickCombo";

    private readonly Bridge _bridge = new(
        new BridgeFiles(BridgeFiles.DefaultFolder()),
        () => DateTime.UtcNow,
        () => NoticesSwitch.IsOn(BridgeFiles.DefaultFolder()));

    private readonly BridgeFiles _files = new(BridgeFiles.DefaultFolder());
    private readonly SessionKeeper _session;
    private SynchronizationContext? _ui;
    private FileSystemWatcher? _sessionWatch;
    private StickComboShield? _shield;

    public PlayniteBridgePlugin(IPlayniteAPI api)
        : base(api)
    {
        // E12c: Playnite's own options object, by public names; the music through the SDK.
        _session = new SessionKeeper(_files, new ReflectedSessionSettings(
            ReflectedSessionSettings.FindPlayniteAppSettings,
            () => PlayniteApi.ApplicationSettings.Fullscreen.IsMusicMuted,
            muted => PlayniteApi.ApplicationSettings.Fullscreen.IsMusicMuted = muted));
    }

    /// <summary>Fixed for good: Playnite keys the plugin's data by it.</summary>
    public override Guid Id { get; } = new("6f1d6c2e-5b0a-4a52-9a43-2f6d8c1b7e35");

    public override void OnApplicationStarted(OnApplicationStartedEventArgs args)
    {
        Run(_bridge.ApplicationStarted);
        _ui = SynchronizationContext.Current;
        Run(WatchSession);
        Run(SyncSession);
        Run(StartShield);
    }

    /// <summary>E12d: "SunshineHelper: Restore the PC" in Playnite's main menu, only with the app's
    /// <c>playnite.rescueMenu</c> switch on. Picking it drops a file; the app does the restoring.</summary>
    public override IEnumerable<MainMenuItem> GetMainMenuItems(GetMainMenuItemsArgs args)
    {
        if (!NoticesSwitch.IsOn(BridgeFiles.DefaultFolder(), RescueSwitchKey))
        {
            yield break;
        }

        bool portuguese = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt";
        yield return new MainMenuItem
        {
            MenuSection = "@SunshineHelper",
            Description = portuguese ? "Restaurar o PC" : "Restore the PC",
            Action = _ => Run(() =>
            {
                bool written = _bridge.RescueRequested();
                _log.Info(written ? "SunshineHelper bridge: restore requested." : "SunshineHelper bridge: restore request could not be written.");
            }),
        };
    }

    public override void OnApplicationStopped(OnApplicationStoppedEventArgs args) =>
        Run(() =>
        {
            _sessionWatch?.Dispose();
            _shield?.Dispose();
        });

    public override void OnGameStarting(OnGameStartingEventArgs args)
    {
        Run(SyncSession); // Before Playnite decides whether to minimize.
        Run(() =>
        {
            // The outcome only (no game name): tells an unwritten notice from one the app missed.
            NoticeOutcome outcome = _bridge.GameStarting(args?.Game?.Name, args?.Game?.InstallDirectory, args?.Game?.Source?.Name, CoverOf(args?.Game));
            _log.Info($"SunshineHelper bridge: start notice {outcome}.");
        });
    }

    public override void OnGameStartupCancelled(OnGameStartupCancelledEventArgs args) =>
        Run(() => _bridge.GameStartupCancelled(args?.Game?.Name, args?.Game?.InstallDirectory, args?.Game?.Source?.Name, CoverOf(args?.Game)));

    public override void OnGameStarted(OnGameStartedEventArgs args) =>
        Run(() => _bridge.GameStarted(args?.Game?.Name, args?.StartedProcessId ?? 0, args?.Game?.InstallDirectory, args?.Game?.Source?.Name, CoverOf(args?.Game)));

    public override void OnGameStopped(OnGameStoppedEventArgs args)
    {
        Run(() => _bridge.GameStopped(args?.Game?.Name, args?.Game?.InstallDirectory, args?.Game?.Source?.Name));
        Run(SyncSession); // Playnite unmuted its music for the menu: muted again while the session is on.
    }

    /// <summary>The app writes and deletes <c>playnite-session.json</c> (E12c): by file system event, never by polling
    /// (P13). The change is handed to Playnite's own thread, where its options live.</summary>
    private void WatchSession()
    {
        Directory.CreateDirectory(BridgeFiles.DefaultFolder());
        FileSystemWatcher watch = new(BridgeFiles.DefaultFolder(), BridgeFiles.SessionFileName);
        FileSystemEventHandler changed = (_, _) => OnUi(SyncSession);
        watch.Created += changed;
        watch.Deleted += changed;
        watch.Renamed += (_, _) => OnUi(SyncSession);
        watch.EnableRaisingEvents = true;
        _sessionWatch = watch;
    }

    private void OnUi(Action action)
    {
        if (_ui is null)
        {
            Run(action);
        }
        else
        {
            // Playnite has no JoinableTaskFactory: its own UI context, fire and forget, is the plugin's way in.
#pragma warning disable VSTHRD001
            _ui.Post(_ => Run(action), null);
#pragma warning restore VSTHRD001
        }
    }

    /// <summary>D-OVERLAY-PLAYNITE-ENTRADA: only in a stream session and only with the app's switch on.</summary>
    private void StartShield()
    {
        _shield = new StickComboShield(() =>
            _files.Exists(BridgeFiles.SessionFileName) && NoticesSwitch.IsOn(BridgeFiles.DefaultFolder(), StickShieldKey));
        _shield.Start();
    }

    private void SyncSession()
    {
        SessionSync result = _session.Sync(gameRunning: _files.Exists(BridgeFiles.GameFileName));
        if (result != SessionSync.None)
        {
            _log.Info($"SunshineHelper bridge: session options {result}.");
        }
    }

    /// <summary>The full path of the cover Playnite already keeps for the game; empty when it has none or the file is
    /// gone. Only a path: the extension never reads, copies or downloads the image (ADR 0060, section 38.3).</summary>
    private string CoverOf(Game? game)
    {
        if (string.IsNullOrWhiteSpace(game?.CoverImage))
        {
            return string.Empty;
        }

        string path = PlayniteApi.Database.GetFullFilePath(game!.CoverImage);
        return !string.IsNullOrEmpty(path) && File.Exists(path) ? path : string.Empty;
    }

    // The border: nothing the bridge does may break Playnite. The log names only the error type (no game name, no path).
#pragma warning disable CA1031 // Catch a more specific exception type: this is the plugin's entry point.
    private static void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            _log.Error($"SunshineHelper bridge: event failed ({ex.GetType().Name}).");
        }
    }
#pragma warning restore CA1031
}

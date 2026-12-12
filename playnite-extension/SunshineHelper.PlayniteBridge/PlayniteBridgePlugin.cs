using System;
using System.IO;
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

    private readonly Bridge _bridge = new(
        new BridgeFiles(BridgeFiles.DefaultFolder()),
        () => DateTime.UtcNow,
        () => NoticesSwitch.IsOn(BridgeFiles.DefaultFolder()));

    public PlayniteBridgePlugin(IPlayniteAPI api)
        : base(api)
    {
    }

    /// <summary>Fixed for good: Playnite keys the plugin's data by it.</summary>
    public override Guid Id { get; } = new("6f1d6c2e-5b0a-4a52-9a43-2f6d8c1b7e35");

    public override void OnApplicationStarted(OnApplicationStartedEventArgs args) => Run(_bridge.ApplicationStarted);

    public override void OnGameStarting(OnGameStartingEventArgs args) =>
        Run(() => _bridge.GameStarting(args?.Game?.Name, args?.Game?.InstallDirectory, args?.Game?.Source?.Name, CoverOf(args?.Game)));

    public override void OnGameStartupCancelled(OnGameStartupCancelledEventArgs args) =>
        Run(() => _bridge.GameStartupCancelled(args?.Game?.Name, args?.Game?.InstallDirectory, args?.Game?.Source?.Name, CoverOf(args?.Game)));

    public override void OnGameStarted(OnGameStartedEventArgs args) =>
        Run(() => _bridge.GameStarted(args?.Game?.Name, args?.StartedProcessId ?? 0, args?.Game?.InstallDirectory, args?.Game?.Source?.Name, CoverOf(args?.Game)));

    public override void OnGameStopped(OnGameStoppedEventArgs args) =>
        Run(() => _bridge.GameStopped(args?.Game?.Name, args?.Game?.InstallDirectory, args?.Game?.Source?.Name));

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

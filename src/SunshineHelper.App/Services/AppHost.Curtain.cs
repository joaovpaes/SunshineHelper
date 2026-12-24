using System.IO;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Infrastructure.Launcher;
using SunshineHelper.Infrastructure.Pause;
using SunshineHelper.Infrastructure.Playnite;
using SunshineHelper.Infrastructure.Transitions;

namespace SunshineHelper.App.Services;

/// <summary>What the curtain and the waiting card are made of, and the pictures of the cards.</summary>
internal sealed partial class AppHost
{
    /// <summary>The channel's events for the curtain (E23c), raised on a background thread.</summary>
    public event Action<string, ClientProfile, DesiredEnvironment>? StreamStarting
    {
        add => _handler.SessionApplying += value;
        remove => _handler.SessionApplying -= value;
    }

    public event Action<bool>? StreamApplied
    {
        add => _handler.SessionApplyFinished += value;
        remove => _handler.SessionApplyFinished -= value;
    }

    public event Action? StreamEnded
    {
        add => _handler.SessionEndAnswered += value;
        remove => _handler.SessionEndAnswered -= value;
    }

    /// <summary>The curtain service over the real windows and processes; <paramref name="notices"/> is Playnite's
    /// notice file, for the caller to watch.</summary>
    internal CurtainService CreateCurtain(ICurtainSurface surface, Action<Action> post, out IPlayniteNoticeSource notices)
    {
        var covers = new CurtainCoverStore(
            CoverFolder(SettingsFile),
            _diagnosticLog,
            cards: CardFolder(SettingsFile));
        notices = new FilePlayniteNoticeSource();
        return new CurtainService(
            surface,
            new WindowsWindowCoverage(),
            new WindowsCurtainWindows(),
            _gameWindows,
            new WindowsProcessController(),
            new WindowsGameProcessSearch(),
            GameTargets,
            Settings,
            notices,
            covers,
            TimeProvider.System,
            _diagnosticLog,
            new WindowsGameWindowWatch(post),
            _playniteGame,
            new LauncherIdentifier(new WindowsLauncherPrograms()),
            Live,
            new WindowsEndSessionPlaynite().GateRunning,
            _sessionCursor);
    }

    /// <summary>The "waiting for the controller" card's rules (I33), over the real controllers.</summary>
    internal ControllerWaitNotice CreateControllerWaitNotice() =>
        new(GamepadReader, TimeProvider.System, _diagnosticLog);

    /// <summary>The profile's own picture, when its card uses one and the file is still there.</summary>
    internal string? CardImage(ProfileCurtainSettings curtain) => curtain is { Kind: CurtainCardKind.Image, ImageFile: { } file }
        ? new CurtainCoverStore(CoverFolder(SettingsFile), _diagnosticLog, cards: CardFolder(SettingsFile)).CardImage(file)
        : null;

    /// <summary>Copies the picture chosen for a card into the app's folder and returns the copy's name; null when it
    /// cannot be used.</summary>
    internal string? ImportCardImage(string path) =>
        new CurtainCoverStore(CoverFolder(SettingsFile), _diagnosticLog, cards: CardFolder(SettingsFile)).ImportCard(path);

    /// <summary>The user's own pictures for the profiles' cards: not a cache, never deleted by the app's limits.</summary>
    private static string CardFolder(string settingsFile) =>
        Path.Combine(Path.GetDirectoryName(settingsFile) ?? string.Empty, "cartoes");

    private static string CoverFolder(string settingsFile) =>
        Path.Combine(Path.GetDirectoryName(settingsFile) ?? string.Empty, "cache", "capas");
}

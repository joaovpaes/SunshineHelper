using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.DesktopMode;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Settings;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Protocol;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// What <c>OverlaySession</c> uses from the app (ROADMAP PC2a): exactly the members of
/// <c>AppHost</c> it called before, so the app passes itself and the characterization
/// tests pass a fake. No member here does anything of its own.
/// </summary>
public interface IOverlayServices
{
    CurrentSettingsHolder Settings { get; }

    /// <summary>What the app knows of the stream in progress (ADR 0069). The overlay notes there that it is open.</summary>
    LiveSessionOwner Live { get; }

    GameNameResolver GameNames { get; }

    SessionStatusReader Status { get; }

    GamePauseService Pause { get; }

    /// <summary>True while this app has Playnite muted (the note of ADR 0063 exists); read-only, for the
    /// "Playnite muted" chip of the home screen.</summary>
    bool PlayniteMuted { get; }

    /// <summary>The open game, for the card of the home screen (E27a); null when there is none.</summary>
    Task<OverlayGame?> CurrentGameAsync() => Task.FromResult<OverlayGame?>(null);

    /// <summary>Whether RTSS is closed and the overlay can start it (E27b).</summary>
    Task<RtssWarning> ReadRtssAsync() => Task.FromResult(RtssWarning.None);

    /// <summary>Starts RTSS without administrator; false when Windows did not take the request.</summary>
    Task<bool> OpenRtssAsync() => Task.FromResult(false);

    /// <summary>Whether RTSS shows its statistics over the game (I32); null while RTSS is closed.</summary>
    Task<bool?> ReadRtssOsdAsync() => Task.FromResult<bool?>(null);

    /// <summary>Asks RTSS to show or hide its statistics and returns what it reads afterwards (I32).</summary>
    Task<bool?> SetRtssOsdAsync(bool visible) => Task.FromResult<bool?>(null);

    /// <summary>Whether this session hides the mouse pointer now (I41b); null while no session can undo a change.</summary>
    bool? CursorHidden => null;

    /// <summary>Hides or shows the mouse pointer and returns the state afterwards (I41b).</summary>
    Task<bool?> SetCursorHiddenAsync(bool hidden) => Task.FromResult<bool?>(null);

    /// <summary>Whether "End session" can work: the launch-wait gate runs (I43a, ADR 0068).</summary>
    Task<bool> CanEndSessionAsync() => Task.FromResult(false);

    /// <summary>Asks the game and then Playnite to close, so that the stream ends (I43a).</summary>
    Task<EndSessionOutcome> EndSessionAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new EndSessionOutcome(EndSessionResult.NoGate));

    /// <summary>Gets the game and Playnite out of the way and shows Windows (CE5, ADR 0070).</summary>
    Task<DesktopModeResult> OpenDesktopModeAsync(CancellationToken cancellationToken) => Task.FromResult(DesktopModeResult.NoStream);

    /// <summary>Hides Windows again; nothing outside the desktop mode. <paramref name="why"/> goes to the log.</summary>
    Task LeaveDesktopModeAsync(string why, CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>What did not work at the start of the stream (PV10), handed over once; empty when nothing to tell.</summary>
    IReadOnlyList<UserNotice> TakeStartNotices() => [];

    WindowActionService WindowActions { get; }

    OverlayFrontService OverlayFront { get; }

    /// <summary>Keeps the overlay's buttons away from Playnite (D-OVERLAY-PLAYNITE-ENTRADA); null when the host has
    /// none.</summary>
    PlayniteOverlayQuiet? PlayniteQuiet => null;

    CloseGameService? CloseGame { get; }

    /// <summary>Finds the game Playnite points at, for "Close the game" (E19c-2); null when the
    /// host has none.</summary>
    PauseTargetResolver? GameTargets => null;

    /// <summary>The alert of the close-game combo, which also says how "Close the game" from the
    /// overlay went (E19c-2); null when the host shows none.</summary>
    CloseGameAlertModel? CloseGameAlert => null;

    IGamepadReader GamepadReader { get; }

    IKeyboardSender KeyboardSender { get; }

    ForegroundWindow GetGameForeground();

    void Log(DiagnosticLevel level, string source, string message);

    /// <summary>The same line with its event code (M19); a host with no use for the code drops it.</summary>
    void Log(DiagnosticLevel level, string source, DiagnosticEvent logEvent, string message) =>
        Log(level, source, message);

    /// <summary>"Mark problem" (T3): keeps the log, a picture and the game. Blocking (reads files,
    /// takes the picture): the caller runs it off the UI thread. Never throws.</summary>
    ProblemMark MarkProblem(ProblemOrigin origin);

    /// <summary>Grows each time a stream ends (Sunshine's log or the Trigger's "Quit"). After "Restore now"
    /// there is no session left to watch, so this is how the overlay knows the stream is over.</summary>
    int StreamEndCount { get; }

    Task<ChannelResponse> RestoreNowAsync(CancellationToken cancellationToken);

    Task<SessionChangeResult> ChangeEnvironmentAsync(string sessionId, ActiveEnvironment active, CancellationToken cancellationToken);

    Task UpdateSettingsAsync(Func<AppSettings, AppSettings> change, CancellationToken cancellationToken);

    IDisposable SuspendCombos();
}

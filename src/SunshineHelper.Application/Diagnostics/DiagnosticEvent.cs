namespace SunshineHelper.Application.Diagnostics;

/// <summary>
/// A numbered kind of log line (M19, addendum of 2026-12-09 to ADR 0044), so a reader finds an event
/// by its code and not by a phrase that someone may reword. A code is never reused.
/// </summary>
public readonly record struct DiagnosticEvent(int Id, string Name);

/// <summary>
/// Every event code of the app. The thousands digit is the area: 1xxx channel and session · 2xxx overlay
/// and controller · 3xxx pause · 4xxx close game · 5xxx audio · 6xxx launcher and Playnite · 7xxx monitoring ·
/// 8xxx devices and windows · 9xxx diagnostics, cost and app. Code 0 (<see cref="None"/>) is a line without one.
/// </summary>
public static class DiagnosticEvents
{
    public static DiagnosticEvent None => default;

    public static DiagnosticEvent SessionStartAnswered { get; } = new(1001, "session-start-answered");

    public static DiagnosticEvent SessionEndAnswered { get; } = new(1002, "session-end-answered");

    public static DiagnosticEvent OverlayOpenReport { get; } = new(2001, "overlay-open-report");

    /// <summary>The overlay's frame came late: presses of the controller are read in between (D-OVERLAY-FECHAR-SEGUNDO-A).</summary>
    public static DiagnosticEvent OverlaySlowFrame { get; } = new(2002, "overlay-slow-frame");

    /// <summary>The administrator task was read ahead of the first pause (D-OVERLAY-PRIMEIRA-ABERTURA).</summary>
    public static DiagnosticEvent OverlayWarmUp { get; } = new(2003, "overlay-warm-up");

    /// <summary>RTSS's statistics shown or hidden from the overlay, or back as they were at the session's end (I32).</summary>
    public static DiagnosticEvent RtssOsdChanged { get; } = new(2004, "rtss-osd-changed");

    /// <summary>RTSS did not take a change of its statistics, from the overlay or at the session's end (I32).</summary>
    public static DiagnosticEvent RtssOsdRefused { get; } = new(2005, "rtss-osd-refused");

    /// <summary>The overlay window was shown once outside the screen, ahead of the first opening (D-OVERLAY-PRIMEIRA-ABERTURA).</summary>
    public static DiagnosticEvent OverlayWindowWarmUp { get; } = new(2008, "overlay-window-warm-up");

    /// <summary>The overlay made a profile for the device of the session (I42).</summary>
    public static DiagnosticEvent ProfileCreated { get; } = new(2009, "profile-created");

    /// <summary>The overlay could not make a profile for the device (I42).</summary>
    public static DiagnosticEvent ProfileNotCreated { get; } = new(2010, "profile-not-created");

    /// <summary>The overlay's frames over 100 ms by screen, with the changes of screen apart, when it closes (EV6).</summary>
    public static DiagnosticEvent OverlayFrames { get; } = new(2011, "overlay-frames");

    /// <summary>What a press asked for stopped halfway: the buttons were given back (D-OVERLAY-PRESO-NO-ERRO).</summary>
    public static DiagnosticEvent OverlayActionStopped { get; } = new(2012, "overlay-action-stopped");

    public static DiagnosticEvent PauseApplied { get; } = new(3001, "pause-applied");

    public static DiagnosticEvent PauseSkipped { get; } = new(3002, "pause-skipped");

    public static DiagnosticEvent PauseTarget { get; } = new(3003, "pause-target");

    public static DiagnosticEvent PauseAdminGame { get; } = new(3004, "pause-admin-game");

    public static DiagnosticEvent LauncherPaused { get; } = new(3005, "launcher-paused");

    public static DiagnosticEvent LauncherNotPaused { get; } = new(3006, "launcher-not-paused");

    public static DiagnosticEvent Resumed { get; } = new(3007, "resumed");

    public static DiagnosticEvent ResumeFailed { get; } = new(3008, "resume-failed");

    public static DiagnosticEvent PausedFileProblem { get; } = new(3009, "paused-file-problem");

    public static DiagnosticEvent CloseIgnored { get; } = new(4001, "close-ignored");

    public static DiagnosticEvent CloseProtected { get; } = new(4002, "close-protected");

    public static DiagnosticEvent CloseNotInspectable { get; } = new(4003, "close-not-inspectable");

    public static DiagnosticEvent CloseConfirmationExpired { get; } = new(4004, "close-confirmation-expired");

    public static DiagnosticEvent CloseAsked { get; } = new(4005, "close-asked");

    public static DiagnosticEvent CloseNeedsSecondHold { get; } = new(4006, "close-needs-second-hold");

    public static DiagnosticEvent CloseTask { get; } = new(4007, "close-task");

    public static DiagnosticEvent CloseLauncherTarget { get; } = new(4008, "close-launcher-target");

    public static DiagnosticEvent CloseForceFailed { get; } = new(4009, "close-force-failed");

    public static DiagnosticEvent CloseForced { get; } = new(4010, "close-forced");

    public static DiagnosticEvent CloseLauncherToFront { get; } = new(4011, "close-launcher-to-front");

    /// <summary>A game that "did not close" in time exited on its own within the confirmation window.</summary>
    public static DiagnosticEvent CloseLate { get; } = new(4012, "close-late");

    /// <summary>A game that was asked to close stayed without a window, and the app ended it (CE1).</summary>
    public static DiagnosticEvent CloseStuckEnded { get; } = new(4013, "close-stuck-ended");

    /// <summary>The same, but the app did not end it; the line says why.</summary>
    public static DiagnosticEvent CloseStuckLeft { get; } = new(4014, "close-stuck-left");

    public static DiagnosticEvent QuitSkipped { get; } = new(4021, "quit-skipped");

    public static DiagnosticEvent QuitAsked { get; } = new(4022, "quit-asked");

    public static DiagnosticEvent QuitClosed { get; } = new(4023, "quit-closed");

    public static DiagnosticEvent QuitAdminRefused { get; } = new(4024, "quit-admin-refused");

    public static DiagnosticEvent QuitStillOpen { get; } = new(4025, "quit-still-open");

    public static DiagnosticEvent RequestReceived { get; } = new(1003, "request-received");

    public static DiagnosticEvent InProcessEndAnswered { get; } = new(1004, "in-process-end-answered");

    public static DiagnosticEvent InProcessChangeAnswered { get; } = new(1005, "in-process-change-answered");

    public static DiagnosticEvent LeftoverSessionRestored { get; } = new(1006, "leftover-session-restored");

    public static DiagnosticEvent ResumeSameClient { get; } = new(1007, "session-same-client-resumed");

    public static DiagnosticEvent SessionSummary { get; } = new(1008, "session-summary");

    public static DiagnosticEvent StreamedApp { get; } = new(1009, "streamed-app");

    /// <summary>What the app knows about the stream and its game changed (ADR 0069): never a name, a store or a path.</summary>
    public static DiagnosticEvent LiveSessionChanged { get; } = new(1010, "live-session-changed");

    /// <summary>The snapshot on disk could not be read, or this version does not understand it (REF3).</summary>
    public static DiagnosticEvent SnapshotNotRead { get; } = new(1011, "snapshot-not-read");

    /// <summary>The snapshot could not be written; the lines around it say whether the session went on (REF3).</summary>
    public static DiagnosticEvent SnapshotNotWritten { get; } = new(1012, "snapshot-not-written");

    /// <summary>The snapshot stayed on disk after everything was put back (REF3).</summary>
    public static DiagnosticEvent SnapshotNotDeleted { get; } = new(1013, "snapshot-not-deleted");

    /// <summary>The profile did not go in, and why, even when the Trigger had already stopped waiting (REF3).</summary>
    public static DiagnosticEvent SessionStartFailed { get; } = new(1014, "session-start-failed");

    /// <summary>Windows did not say which start of the PC this is, so a restart would go unnoticed (REF3).</summary>
    public static DiagnosticEvent BootNotIdentified { get; } = new(1015, "boot-not-identified");

    public static DiagnosticEvent ControllerReadFailed { get; } = new(2101, "controller-read-failed");

    public static DiagnosticEvent ControllerProfileReadFailed { get; } = new(2102, "controller-profile-read-failed");

    public static DiagnosticEvent ControllerDisconnected { get; } = new(2103, "controller-disconnected");

    public static DiagnosticEvent ControllerConnected { get; } = new(2104, "controller-connected");

    public static DiagnosticEvent ComboCancelled { get; } = new(2105, "combo-cancelled");

    public static DiagnosticEvent ComboFired { get; } = new(2106, "combo-fired");

    public static DiagnosticEvent ControllersWatching { get; } = new(2107, "controllers-watching");

    /// <summary>The "waiting for the controller" card shown or hidden, and how long the controller took (I33).</summary>
    public static DiagnosticEvent ControllerWaitNotice { get; } = new(2108, "controller-wait-notice");

    public static DiagnosticEvent FrontOwnProcessUnreadable { get; } = new(2201, "front-own-process-unreadable");

    public static DiagnosticEvent FrontNotAllowed { get; } = new(2202, "front-not-allowed");

    public static DiagnosticEvent FrontTaken { get; } = new(2203, "front-taken");

    public static DiagnosticEvent FrontTaskOutdated { get; } = new(2204, "front-task-outdated");

    public static DiagnosticEvent FrontTaskRefused { get; } = new(2205, "front-task-refused");

    public static DiagnosticEvent FrontTaskNoAnswer { get; } = new(2206, "front-task-no-answer");

    public static DiagnosticEvent FrontTaskNotStarted { get; } = new(2207, "front-task-not-started");

    public static DiagnosticEvent QuitAfterDisconnect { get; } = new(4026, "quit-after-disconnect");

    public static DiagnosticEvent QuitNoSession { get; } = new(4027, "quit-no-session");

    /// <summary>"End session" (ADR 0068): whether Playnite recorded the end of the game.</summary>
    public static DiagnosticEvent EndSessionGame { get; } = new(4031, "end-session-game");

    /// <summary>"End session" stopped halfway, and why; the stream goes on.</summary>
    public static DiagnosticEvent EndSessionStopped { get; } = new(4032, "end-session-stopped");

    /// <summary>"End session" closed Playnite.</summary>
    public static DiagnosticEvent EndSessionDone { get; } = new(4033, "end-session-done");

    /// <summary>What keeps the stream open after Playnite closed (CE3).</summary>
    public static DiagnosticEvent StreamHeld { get; } = new(4034, "stream-held");

    /// <summary>A program that kept the stream open was ended (CE3).</summary>
    public static DiagnosticEvent StreamLeftoverEnded { get; } = new(4035, "stream-leftover-ended");

    public static DiagnosticEvent CloseGameFailed { get; } = new(4028, "close-failed");

    public static DiagnosticEvent AudioRecovery { get; } = new(5001, "audio-recovery");

    public static DiagnosticEvent AudioAdjustFailed { get; } = new(5002, "audio-adjust-failed");

    public static DiagnosticEvent AudioUnmuteFailed { get; } = new(5003, "audio-unmute-failed");

    public static DiagnosticEvent AudioNewSession { get; } = new(5004, "audio-new-session");

    public static DiagnosticEvent AudioWatcherStarted { get; } = new(5005, "audio-watcher-started");

    public static DiagnosticEvent AudioMuted { get; } = new(5007, "audio-muted");

    public static DiagnosticEvent AudioUnmuted { get; } = new(5008, "audio-unmuted");

    public static DiagnosticEvent AudioStaleGameSignal { get; } = new(5006, "audio-stale-game-signal");

    public static DiagnosticEvent LaunchStarted { get; } = new(6001, "launch-started");

    public static DiagnosticEvent LaunchNotReopening { get; } = new(6002, "launch-not-reopening");

    public static DiagnosticEvent LaunchShutdownFailed { get; } = new(6003, "launch-shutdown-failed");

    public static DiagnosticEvent LaunchReopening { get; } = new(6004, "launch-reopening");

    public static DiagnosticEvent LaunchNotClosed { get; } = new(6005, "launch-not-closed");

    public static DiagnosticEvent LaunchEnding { get; } = new(6006, "launch-ending");

    public static DiagnosticEvent LaunchNoProgram { get; } = new(6007, "launch-no-program");

    public static DiagnosticEvent LaunchUnexpected { get; } = new(6008, "launch-unexpected");

    public static DiagnosticEvent LaunchSafeStartCleared { get; } = new(6009, "launch-safe-start-cleared");

    public static DiagnosticEvent LaunchSafeStartNotCleared { get; } = new(6010, "launch-safe-start-not-cleared");

    public static DiagnosticEvent LaunchDesktopNotRecorded { get; } = new(6011, "launch-desktop-not-recorded");

    /// <summary>The person switched to window mode during the stream (addendum 11 of ADR 0062).</summary>
    public static DiagnosticEvent LaunchModeSwitch { get; } = new(6012, "launch-mode-switch");

    public static DiagnosticEvent GameNameResolved { get; } = new(6101, "game-name-resolved");

    /// <summary>Playnite in front told it is the active program, or why not (D-PLAYNITE-CONTROLE-SAIDA).</summary>
    public static DiagnosticEvent PlayniteActivation { get; } = new(6203, "playnite-activation");

    /// <summary>Playnite told it is not the active program while the overlay is open, or active again when it closes
    /// (D-OVERLAY-PLAYNITE-ENTRADA).</summary>
    public static DiagnosticEvent PlayniteQuiet { get; } = new(6204, "playnite-quiet");

    public static DiagnosticEvent PlayniteRescueRequested { get; } = new(6201, "playnite-rescue-requested");

    public static DiagnosticEvent PlayniteRescueIgnored { get; } = new(6202, "playnite-rescue-ignored");

    /// <summary>Desktop Playnite, closed by the launch-wait gate, at the end of the stream (ADR 0062, addendum 10).</summary>
    public static DiagnosticEvent PlayniteDesktopReopen { get; } = new(6205, "playnite-desktop-reopen");

    public static DiagnosticEvent SilentLauncherOpened { get; } = new(6401, "silent-launcher-opened");

    public static DiagnosticEvent SilentLauncherNotOpened { get; } = new(6402, "silent-launcher-not-opened");

    public static DiagnosticEvent SilentLauncherCloseAsked { get; } = new(6403, "silent-launcher-close-asked");

    public static DiagnosticEvent SilentLauncherLeftOpen { get; } = new(6404, "silent-launcher-left-open");

    public static DiagnosticEvent SilentLauncherClosePostponed { get; } = new(6405, "silent-launcher-close-postponed");

    public static DiagnosticEvent SilentLauncherFileProblem { get; } = new(6406, "silent-launcher-file-problem");

    /// <summary>One line per game: the store it came from and whether a launcher window got in front.</summary>
    public static DiagnosticEvent LauncherGameReport { get; } = new(6407, "game-launcher-report");

    public static DiagnosticEvent CurtainShown { get; } = new(6301, "curtain-shown");

    public static DiagnosticEvent CurtainLeft { get; } = new(6302, "curtain-left");

    public static DiagnosticEvent CurtainTimedOut { get; } = new(6303, "curtain-timed-out");

    /// <summary>A store's window in the way of the curtain: minimized, asked about, shown or waited for.</summary>
    public static DiagnosticEvent CurtainLauncher { get; } = new(6304, "curtain-launcher");

    /// <summary>Which picture a game's card got (never the path).</summary>
    public static DiagnosticEvent CurtainCover { get; } = new(6305, "curtain-cover");

    /// <summary>A notice from Playnite reached the app: used or ignored, and why (never the game's name).</summary>
    public static DiagnosticEvent CurtainNotice { get; } = new(6306, "curtain-notice");

    /// <summary>The watched game's window went: what was in front and how long the game had been in front (D-CORTINA-SAIDA-PELO-JOGO).</summary>
    public static DiagnosticEvent CurtainGameGone { get; } = new(6307, "curtain-game-gone");

    /// <summary>Another window kept the front after the game was closed, so Playnite was asked for again (D-CORTINA-JANELA-NA-FRENTE).</summary>
    public static DiagnosticEvent CurtainPlayniteAsked { get; } = new(6308, "curtain-playnite-asked");

    /// <summary>The curtain asked about a game that was asked to close and still has its window, or got the answer (CE1).</summary>
    public static DiagnosticEvent CurtainGameAsked { get; } = new(6309, "curtain-game-asked");

    /// <summary>A curtain that takes long showed its way out, or the person took it (CE2).</summary>
    public static DiagnosticEvent CurtainExit { get; } = new(6310, "curtain-exit");

    /// <summary>The taskbar's "automatically hide" turned on for the session or back off (E25a).</summary>
    public static DiagnosticEvent TaskbarChanged { get; } = new(6501, "taskbar-changed");

    public static DiagnosticEvent TaskbarNotRestored { get; } = new(6502, "taskbar-not-restored");

    /// <summary>The black session backdrop shown or taken down (E25b).</summary>
    public static DiagnosticEvent BackdropChanged { get; } = new(6503, "backdrop-changed");

    /// <summary>What Windows' "do not disturb when playing a game" rule says at the session's start (E25c).</summary>
    public static DiagnosticEvent GameDoNotDisturbRead { get; } = new(6504, "game-do-not-disturb-read");

    /// <summary>The mouse pointer hidden for the session or the person's pointers reloaded (I41).</summary>
    public static DiagnosticEvent CursorChanged { get; } = new(6505, "cursor-changed");

    public static DiagnosticEvent CursorNotRestored { get; } = new(6506, "cursor-not-restored");

    /// <summary>The desktop mode opened or closed, and why (CE5).</summary>
    public static DiagnosticEvent DesktopModeChanged { get; } = new(6507, "desktop-mode-changed");

    /// <summary>The desktop mode did not open: a window stayed in the way, or there is no stream (CE5).</summary>
    public static DiagnosticEvent DesktopModeRefused { get; } = new(6508, "desktop-mode-refused");

    public static DiagnosticEvent WatchdogCheckFailed { get; } = new(7001, "watchdog-check-failed");

    public static DiagnosticEvent WatchdogSunshineGone { get; } = new(7002, "watchdog-sunshine-gone");

    public static DiagnosticEvent WatchdogNoProcess { get; } = new(7003, "watchdog-no-process");

    public static DiagnosticEvent WatchdogWatching { get; } = new(7004, "watchdog-watching");

    public static DiagnosticEvent TriggerCheckFailed { get; } = new(7011, "trigger-check-failed");

    public static DiagnosticEvent TriggerBack { get; } = new(7012, "trigger-back");

    public static DiagnosticEvent TriggerMissing { get; } = new(7013, "trigger-missing");

    public static DiagnosticEvent VirtualGamepadOk { get; } = new(7014, "virtual-gamepad-ok");

    public static DiagnosticEvent VirtualGamepadProblem { get; } = new(7015, "virtual-gamepad-problem");

    public static DiagnosticEvent VirtualGamepadCheckFailed { get; } = new(7016, "virtual-gamepad-check-failed");

    public static DiagnosticEvent SunshineLogEvent { get; } = new(7021, "sunshine-log-event");

    public static DiagnosticEvent DevicesReadFailed { get; } = new(8001, "devices-read-failed");

    public static DiagnosticEvent DevicesInvalid { get; } = new(8002, "devices-invalid");

    public static DiagnosticEvent DevicesWriteFailed { get; } = new(8003, "devices-write-failed");

    public static DiagnosticEvent WindowCloseAsked { get; } = new(8101, "window-close-asked");

    public static DiagnosticEvent WindowGone { get; } = new(8102, "window-gone");

    public static DiagnosticEvent WindowCloseNotDelivered { get; } = new(8103, "window-close-not-delivered");

    public static DiagnosticEvent WindowEndAdminFailed { get; } = new(8104, "window-end-admin-failed");

    public static DiagnosticEvent WindowEndedAdmin { get; } = new(8105, "window-ended-admin");

    public static DiagnosticEvent WindowProtectedChild { get; } = new(8106, "window-protected-child");

    public static DiagnosticEvent WindowEndFailed { get; } = new(8107, "window-end-failed");

    public static DiagnosticEvent WindowEnded { get; } = new(8108, "window-ended");

    public static DiagnosticEvent WindowTargetGone { get; } = new(8109, "window-target-gone");

    public static DiagnosticEvent WindowBlocked { get; } = new(8110, "window-blocked");

    public static DiagnosticEvent WindowNotAllowed { get; } = new(8111, "window-not-allowed");

    public static DiagnosticEvent WindowTaskNotStarted { get; } = new(8112, "window-task-not-started");

    public static DiagnosticEvent WindowTaskRefused { get; } = new(8113, "window-task-refused");

    public static DiagnosticEvent WindowDone { get; } = new(8114, "window-done");

    public static DiagnosticEvent AppStarted { get; } = new(9002, "app-started");

    public static DiagnosticEvent AppStartupProblem { get; } = new(9003, "app-startup-problem");

    public static DiagnosticEvent ProblemMarkNotSaved { get; } = new(9004, "problem-mark-not-saved");

    /// <summary>Frames drawn while the overlay slides in or out, and the longest wait between two (D-OVERLAY-FLUIDEZ-60FPS).</summary>
    public static DiagnosticEvent OverlayAnimationCadence { get; } = new(2006, "overlay-animation-cadence");

    /// <summary>How long each step of an opening of the overlay took, and each request for the focus.</summary>
    public static DiagnosticEvent OverlayOpenSteps { get; } = new(2007, "overlay-open-steps");

    public static DiagnosticEvent ProblemMarked { get; } = new(9005, "problem-marked");

    public static DiagnosticEvent CostSample { get; } = new(9001, "cost-sample");

    public static IReadOnlyList<DiagnosticEvent> All { get; } =
    [
        SessionStartAnswered,
        SessionEndAnswered,
        OverlayOpenReport,
        OverlaySlowFrame,
        OverlayWarmUp,
        OverlayWindowWarmUp,
        RtssOsdChanged,
        RtssOsdRefused,
        OverlayAnimationCadence,
        OverlayOpenSteps,
        PauseApplied,
        PauseSkipped,
        PauseTarget,
        PauseAdminGame,
        LauncherPaused,
        LauncherNotPaused,
        Resumed,
        ResumeFailed,
        PausedFileProblem,
        CloseIgnored,
        CloseProtected,
        CloseNotInspectable,
        CloseConfirmationExpired,
        CloseAsked,
        CloseNeedsSecondHold,
        CloseTask,
        CloseLauncherTarget,
        CloseForceFailed,
        CloseForced,
        CloseLauncherToFront,
        QuitSkipped,
        QuitAsked,
        QuitClosed,
        QuitAdminRefused,
        QuitStillOpen,
        RequestReceived,
        InProcessEndAnswered,
        InProcessChangeAnswered,
        LeftoverSessionRestored,
        ResumeSameClient,
        SessionSummary,
        StreamedApp,
        LiveSessionChanged,
        SnapshotNotRead,
        SnapshotNotWritten,
        SnapshotNotDeleted,
        SessionStartFailed,
        BootNotIdentified,
        ControllerReadFailed,
        ControllerProfileReadFailed,
        ControllerDisconnected,
        ControllerConnected,
        ComboCancelled,
        ComboFired,
        ControllersWatching,
        ControllerWaitNotice,
        FrontOwnProcessUnreadable,
        FrontNotAllowed,
        FrontTaken,
        FrontTaskOutdated,
        FrontTaskRefused,
        FrontTaskNoAnswer,
        FrontTaskNotStarted,
        QuitAfterDisconnect,
        QuitNoSession,
        EndSessionGame,
        EndSessionStopped,
        EndSessionDone,
        StreamHeld,
        StreamLeftoverEnded,
        CloseGameFailed,
        AudioRecovery,
        AudioAdjustFailed,
        AudioUnmuteFailed,
        AudioNewSession,
        AudioWatcherStarted,
        AudioStaleGameSignal,
        AudioMuted,
        AudioUnmuted,
        LaunchStarted,
        LaunchNotReopening,
        LaunchShutdownFailed,
        LaunchReopening,
        LaunchNotClosed,
        LaunchEnding,
        LaunchNoProgram,
        LaunchUnexpected,
        LaunchSafeStartCleared,
        LaunchSafeStartNotCleared,
        LaunchDesktopNotRecorded,
        LaunchModeSwitch,
        GameNameResolved,
        PlayniteRescueRequested,
        PlayniteRescueIgnored,
        PlayniteActivation,
        PlayniteQuiet,
        LauncherGameReport,
        CurtainShown,
        CurtainLeft,
        CurtainTimedOut,
        CurtainLauncher,
        CurtainCover,
        CurtainNotice,
        CurtainGameGone,
        CurtainPlayniteAsked,
        CurtainGameAsked,
        TaskbarChanged,
        TaskbarNotRestored,
        BackdropChanged,
        GameDoNotDisturbRead,
        CursorChanged,
        CursorNotRestored,
        DesktopModeChanged,
        DesktopModeRefused,
        ProfileCreated,
        ProfileNotCreated,
        OverlayFrames,
        OverlayActionStopped,
        WatchdogCheckFailed,
        WatchdogSunshineGone,
        WatchdogNoProcess,
        WatchdogWatching,
        TriggerCheckFailed,
        TriggerBack,
        TriggerMissing,
        VirtualGamepadOk,
        VirtualGamepadProblem,
        VirtualGamepadCheckFailed,
        SunshineLogEvent,
        DevicesReadFailed,
        DevicesInvalid,
        DevicesWriteFailed,
        WindowCloseAsked,
        WindowGone,
        WindowCloseNotDelivered,
        WindowEndAdminFailed,
        WindowEndedAdmin,
        WindowProtectedChild,
        WindowEndFailed,
        WindowEnded,
        WindowTargetGone,
        WindowBlocked,
        WindowNotAllowed,
        WindowTaskNotStarted,
        WindowTaskRefused,
        WindowDone,
        AppStarted,
        AppStartupProblem,
        ProblemMarkNotSaved,
        ProblemMarked,
        CostSample,
    ];
}

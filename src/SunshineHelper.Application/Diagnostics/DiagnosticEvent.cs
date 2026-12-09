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

    public static DiagnosticEvent QuitSkipped { get; } = new(4021, "quit-skipped");

    public static DiagnosticEvent QuitAsked { get; } = new(4022, "quit-asked");

    public static DiagnosticEvent QuitClosed { get; } = new(4023, "quit-closed");

    public static DiagnosticEvent QuitAdminRefused { get; } = new(4024, "quit-admin-refused");

    public static DiagnosticEvent QuitStillOpen { get; } = new(4025, "quit-still-open");

    public static DiagnosticEvent CostSample { get; } = new(9001, "cost-sample");

    public static IReadOnlyList<DiagnosticEvent> All { get; } =
    [
        SessionStartAnswered,
        SessionEndAnswered,
        OverlayOpenReport,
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
        CostSample,
    ];
}

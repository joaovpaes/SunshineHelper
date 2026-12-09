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

    public static DiagnosticEvent CostSample { get; } = new(9001, "cost-sample");

    public static IReadOnlyList<DiagnosticEvent> All { get; } =
    [
        SessionStartAnswered,
        SessionEndAnswered,
        OverlayOpenReport,
        CostSample,
    ];
}

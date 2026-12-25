using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Domain.Tests.Session;

/// <summary>Everything that can happen to the live session, by name, for the facts that must outlive most of it.</summary>
internal static class LiveSessionEvents
{
    private static readonly DateTimeOffset _now = new(2026, 12, 23, 20, 0, 0, TimeSpan.Zero);
    private static readonly ProcessIdentity _charlie = new(200, "Charlie", _now.AddMinutes(-5));

    private static readonly Dictionary<string, Func<LiveSession, LiveSession>> _all = new()
    {
        ["stream starting"] = known => LiveSessionRule.StreamStarting(known, "Tablet", "Sofá", curtain: true),
        ["profile applied"] = LiveSessionRule.ProfileApplied,
        ["stream ended"] = LiveSessionRule.StreamEnded,
        ["Playnite answered"] = known => LiveSessionRule.PlayniteAnswered(known, gameOpen: true),
        ["game still open"] = known => LiveSessionRule.GameStillOpen(known, "Delta", "Steam", @"C:\Games\Delta", "delta.png"),
        ["game starting"] = known => LiveSessionRule.GameStarting(known, "Delta", "Steam", @"C:\Games\Delta", "delta.png"),
        ["start cancelled"] = LiveSessionRule.StartCancelled,
        ["game stopped"] = known => LiveSessionRule.GameStopped(known, _now),
        ["game named"] = known => LiveSessionRule.GameNamed(known, "Echo"),
        ["game on screen"] = known => LiveSessionRule.GameOnScreen(known, _charlie, 2000),
        ["game unwatched"] = LiveSessionRule.GameUnwatched,
        ["game window gone"] = known => LiveSessionRule.GameWindowGone(known, _now.AddMinutes(9)),
        ["game closing"] = known => LiveSessionRule.GameClosing(known, "Echo"),
        ["close requested"] = known => LiveSessionRule.CloseRequested(known, _charlie, _now),
        ["game leaving"] = known => LiveSessionRule.GameLeaving(known, _charlie, _now.AddSeconds(4)),
        ["game asked about"] = known => LiveSessionRule.GameAskedAbout(known, _charlie, new LiveGameQuestion(GameQuestion.StillOpen, _now.AddSeconds(45))),
        ["Playnite left"] = LiveSessionRule.PlayniteLeft,
        ["ending reached"] = known => LiveSessionRule.EndingReached(known, EndSessionStage.ClosingPlaynite),
        ["ending held"] = known => LiveSessionRule.EndingHeldBy(known, new LiveHolder(_charlie, "Charlie", CurtainLauncher.BattleNet)),
        ["ending asks about fewer"] = known => LiveSessionRule.EndingAsksAbout(known, new LiveHolder(_charlie, "Charlie")),
        ["ending answered"] = LiveSessionRule.EndingAnswered,
        ["ending finished"] = known => LiveSessionRule.EndingFinished(known, ended: true),
        ["ending stopped"] = known => LiveSessionRule.EndingFinished(known, ended: false),
        ["store in front"] = known => LiveSessionRule.StoreInFront(known, CurtainLauncher.Ea, 3100),
        ["store hidden"] = known => LiveSessionRule.StoreHidden(known, CurtainLauncher.Ea, 3100),
        ["store left the front"] = LiveSessionRule.StoreLeftFront,
        ["desktop opened"] = LiveSessionRule.DesktopOpened,
        ["desktop closed"] = LiveSessionRule.DesktopClosed,
        ["curtain shown"] = known => LiveSessionRule.ScreenChanged(known, LiveScreens.Curtain, shown: true),
        ["curtain gone"] = known => LiveSessionRule.ScreenChanged(known, LiveScreens.Curtain, shown: false),
        ["overlay shown"] = known => LiveSessionRule.ScreenChanged(known, LiveScreens.Overlay, shown: true),
        ["overlay gone"] = known => LiveSessionRule.ScreenChanged(known, LiveScreens.Overlay, shown: false),
    };

    /// <summary>What is known after <paramref name="what"/> happened.</summary>
    public static LiveSession After(LiveSession before, string what) => _all[what](before);

    /// <summary>The events after which <paramref name="holds"/> is true, in the order above.</summary>
    public static string[] Where(LiveSession before, Func<LiveSession, bool> holds) =>
        [.. _all.Where(one => holds(one.Value(before))).Select(one => one.Key)];
}

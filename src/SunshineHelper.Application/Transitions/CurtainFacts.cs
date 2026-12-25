using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Transitions;

/// <summary>The questions every piece of the curtain asks of what is known about the stream (ADR 0069).</summary>
internal static class CurtainFacts
{
    /// <summary>The choice of the profile the stream connected with, and never in the desktop mode (ADR 0070). The curtain of an
    /// ending session outlives its stream.</summary>
    public static bool CurtainOn(this LiveSession known) => known is { Stream: not { Curtain: false }, Desktop: false };

    public static bool ProfileApplied(this LiveSession known) => known.Stream is { Applied: true };

    /// <summary>The window of the game while it is watched; null when none is, or when it already went.</summary>
    public static LiveGameWindow? WatchedGame(this LiveSession known) => known.Game.Window is { GoneAt: null } window ? window : null;
}

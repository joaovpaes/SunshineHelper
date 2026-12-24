namespace SunshineHelper.Application.Pause;

/// <summary>What one request to pause the game did.</summary>
public enum PauseResult
{
    /// <summary>The game is in the user's pause exceptions (<c>controller.overlay.pauseExceptions</c>).</summary>
    Excepted,

    /// <summary>No stream is on.</summary>
    NoSession,

    /// <summary>A game frozen earlier could not be unfrozen; nothing new is frozen until it is.</summary>
    PreviousStillPaused,

    /// <summary>No window was in front when the overlay opened.</summary>
    NoTarget,

    /// <summary>The program in front could not be identified.</summary>
    NotInspectable,

    /// <summary>The program in front is protected (Windows, Sunshine, this app, the launcher,
    /// the user's list, or it was open before the stream).</summary>
    Protected,

    /// <summary>The launcher is in front and started more than one program with a window.</summary>
    AmbiguousTarget,

    /// <summary>The game runs as administrator and the permission on the General screen is not
    /// there (or is from a version that cannot pause yet).</summary>
    Elevated,

    /// <summary><c>paused.json</c> could not be written, so nothing was frozen.</summary>
    NotSaved,

    /// <summary>The game is frozen.</summary>
    Paused,

    /// <summary>The game was gone by the time the app tried.</summary>
    Gone,

    /// <summary>Windows refused or freezing failed; nothing changed.</summary>
    Failed,
}

/// <summary>A <see cref="PauseResult"/> and, when the program in front is protected, why.</summary>
/// <param name="Result">What the request did.</param>
/// <param name="Detail">Why, when the program was protected.</param>
/// <param name="Source">Where the target was found (<see cref="PauseTargetSources"/>); null without a
/// <see cref="PauseTargetResolver"/> (tests), which keeps the line of each opening as it always was.</param>
public sealed record PauseOutcome(PauseResult Result, string? Detail = null, string? Source = null)
{
    /// <summary>The same run of the administrator task that froze the game also brought the overlay to the front.</summary>
    public bool FrontTaken { get; init; }
}

/// <summary>What one request to unfreeze did.</summary>
public enum ResumeResult
{
    /// <summary>Nothing was frozen.</summary>
    NothingPaused,

    /// <summary>The game runs again.</summary>
    Resumed,

    /// <summary>The game was gone; the record was dropped.</summary>
    Gone,

    /// <summary>Unfreezing failed; the record stays, so the next attempt tries again.</summary>
    Failed,
}

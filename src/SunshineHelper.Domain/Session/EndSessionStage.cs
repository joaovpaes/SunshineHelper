namespace SunshineHelper.Domain.Session;

/// <summary>How far "End session" is, for the curtain (I43b).</summary>
public enum EndSessionStage
{
    /// <summary>Only when there is a game to close.</summary>
    ClosingGame,
    ClosingPlaynite,

    /// <summary>Playnite closed: the gate and Sunshine do the rest.</summary>
    EndingStream,
}

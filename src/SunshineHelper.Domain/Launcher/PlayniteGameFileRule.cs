namespace SunshineHelper.Domain.Launcher;

public enum PlayniteGameFileState
{
    NoGame,

    /// <summary>The Playnite that wrote the file still runs: a game is open through it.</summary>
    GameOpen,

    /// <summary>Left behind by a Playnite that is gone (it closed before the game, or crashed): nobody will
    /// delete it, so it says nothing about a game now.</summary>
    LeftOver,
}

/// <summary>
/// Whether <c>playnite-game.json</c> still means a game is open (docs/adr/0063, F-9: D-MUDO-ARQUIVO-VELHO).
/// The extension deletes the file when the game stops, but only while Playnite runs. So the file counts only
/// when some running Playnite was already open when it was written; one opened later never saw that game.
/// </summary>
public static class PlayniteGameFileRule
{
    public static PlayniteGameFileState Decide(bool fileExists, DateTimeOffset fileWrittenAt, IReadOnlyCollection<DateTimeOffset> playniteStartedAt)
    {
        ArgumentNullException.ThrowIfNull(playniteStartedAt);

        if (!fileExists)
        {
            return PlayniteGameFileState.NoGame;
        }

        foreach (DateTimeOffset started in playniteStartedAt)
        {
            if (started <= fileWrittenAt)
            {
                return PlayniteGameFileState.GameOpen;
            }
        }

        return PlayniteGameFileState.LeftOver;
    }
}

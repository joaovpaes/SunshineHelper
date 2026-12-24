namespace SunshineHelper.Application.Playnite;

/// <summary>
/// <c>playnite-game.json</c>, which the Playnite extension writes when a game starts and deletes when it ends
/// (docs/adr/0022-nome-do-jogo-pela-extensao-do-playnite.md), read in one place for the whole app. It answers two questions, and
/// they differ when a Playnite that is gone left the file behind (docs/adr/0069-um-so-dono-do-estado-da-sessao.md, rule 5).
/// </summary>
public interface IPlayniteGameReader
{
    /// <summary>Does Playnite have a game open? A file left behind does not count: nobody will delete it when that game
    /// ends.</summary>
    bool GameIsOpen();

    /// <summary>Which game may have been left open? A file left behind is a clue: at "Quit" in Moonlight, Sunshine can bring
    /// Playnite down before the app chooses the game to close (ADR 0016, addendum 9). Null when there is no file (no game that
    /// Playnite opened, or no extension) or when it cannot be read or understood: it never throws. Whoever acts on it checks the
    /// process.</summary>
    PlayniteGameRecord? GameThatMayBeOpen();

    /// <summary>Calls <paramref name="changed"/> when the file appears, changes or goes away: by file system event, never by a
    /// polling loop (P13). Each call watches on its own. Dispose to stop.</summary>
    IDisposable Watch(Action changed);
}

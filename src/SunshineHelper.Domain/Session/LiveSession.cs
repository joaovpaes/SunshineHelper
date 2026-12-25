using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Domain.Session;

/// <summary>
/// What the app knows right now about the stream in progress and its game
/// (docs/adr/0069-um-so-dono-do-estado-da-sessao.md). Facts only, and null means "nobody knows", never "no". It lives in
/// memory: putting the PC back depends on the session on disk alone (P2). It informs and never authorizes: whoever closes,
/// pauses or ends a program still checks the process itself.
/// </summary>
public sealed record LiveSession
{
    /// <summary>Before the first stream.</summary>
    public static LiveSession Empty { get; } = new();

    /// <summary>The stream in progress; null when there is none.</summary>
    public LiveStreamFacts? Stream { get; init; }

    /// <summary>The last game the app heard of. Its facts do not all last the same time: see
    /// <see cref="LiveSessionRule"/>.</summary>
    public LiveGameFacts Game { get; init; } = new();

    /// <summary>The last store the app saw in front; null when it saw none, which does not mean none is open.</summary>
    public LiveStoreFacts? Store { get; init; }

    /// <summary>"End session" of the overlay (ADR 0068); null when it is not running.</summary>
    public LiveEnding? Ending { get; init; }

    /// <summary>The person is in the desktop mode, fixing something in Windows
    /// (docs/adr/0070-modo-desktop-para-corrigir-erros.md): no curtain comes up.</summary>
    public bool Desktop { get; init; }

    /// <summary>What the app itself shows now. Whoever shows something says when it goes: some of it outlives the
    /// stream.</summary>
    public LiveScreens Screens { get; init; }
}

/// <param name="Device">The device the stream goes to.</param>
/// <param name="Profile">The name of the profile it connected with.</param>
/// <param name="Curtain">That profile has the curtain, which then also covers the end of the session (ADR 0068).</param>
/// <param name="Applied">The profile is already on the screen.</param>
public sealed record LiveStreamFacts(string Device, string Profile, bool Curtain, bool Applied = false);

/// <summary>What Playnite told about a game, and what the app saw of it on the screen.</summary>
public sealed record LiveGameFacts
{
    public string? Name { get; init; }

    /// <summary>The store it comes from (Steam, EA…).</summary>
    public string? Source { get; init; }

    /// <summary>The install folder.</summary>
    public string? Folder { get; init; }

    public LiveGameCover? Cover { get; init; }

    /// <summary>Whether Playnite still says a game is running. It can say "stopped" of a game of the Xbox store that goes on
    /// (D-CORTINA-FECHAR-SOZINHA).</summary>
    public bool? FollowedByPlaynite { get; init; }

    /// <summary>When Playnite last said a game stopped.</summary>
    public DateTimeOffset? StoppedAt { get; init; }

    /// <summary>The window it had in front; null when nobody watches one, which does not mean it went.</summary>
    public LiveGameWindow? Window { get; init; }

    /// <summary>The last time it was asked to close.</summary>
    public LiveCloseRequest? CloseRequest { get; init; }
}

/// <summary>The picture Playnite sent, with the name of its game: another game never shows it.</summary>
public sealed record LiveGameCover(string Game, string Path);

/// <summary>A window of the game that was in front.</summary>
/// <param name="Process">The program it belongs to, and since when that runs.</param>
/// <param name="Handle">The number Windows gave it.</param>
/// <param name="GoneAt">When it went; null while it is watched.</param>
public sealed record LiveGameWindow(ProcessIdentity Process, nint Handle, DateTimeOffset? GoneAt = null);

/// <summary>A request to close, with the program that got it: another one never inherits it. A person who leaves by the game's
/// own menu asked it too, and its window going is all that is seen of that (CE1).</summary>
/// <param name="Process">The program.</param>
/// <param name="At">When it was asked.</param>
/// <param name="GoneAt">Since when it has no window, while the app counts the time to end it (CE1); null otherwise.</param>
/// <param name="Question">What the app waits for the person to answer about it (CE1); null when it asks nothing.</param>
public sealed record LiveCloseRequest(ProcessIdentity Process, DateTimeOffset At, DateTimeOffset? GoneAt = null, LiveGameQuestion? Question = null);

/// <summary>The person is asked whether to end the game, or what keeps the stream open.</summary>
/// <param name="About">Why.</param>
/// <param name="Until">When the app stops waiting for the answer, and leaves it as it is.</param>
public sealed record LiveGameQuestion(GameQuestion About, DateTimeOffset Until);

public enum GameQuestion
{
    /// <summary>It was asked to close and still has its window: it may be saving, or asking something.</summary>
    StillOpen,

    /// <summary>The person left by its own menu, its window went and the program is stuck.</summary>
    Stuck,

    /// <summary>Not a game: a program opened in the stream that did not close after Playnite, so the stream does not end
    /// (CE3).</summary>
    HoldsStream,
}

/// <summary>The program of a store (Steam, EA…) that came to the front.</summary>
/// <param name="Launcher">Which store.</param>
/// <param name="Window">The number Windows gave its window.</param>
/// <param name="Place">Where the curtain left it; null when nobody knows any more.</param>
public sealed record LiveStoreFacts(CurtainLauncher Launcher, nint Window, LiveStorePlace? Place);

public enum LiveStorePlace
{
    /// <summary>In front, left there for the person.</summary>
    InFront,

    /// <summary>The curtain asked it out of sight. One that refuses is asked again while it is in front.</summary>
    Hidden,
}

/// <param name="Stage">How far it is.</param>
/// <param name="WithGame">There was a game to close first.</param>
/// <param name="WithLeftovers">Something else had to close after Playnite (CE3).</param>
/// <param name="HeldBy">What keeps the stream open now; null when the app knows of nothing.</param>
public sealed record LiveEnding(EndSessionStage Stage, bool WithGame, bool WithLeftovers = false, LiveHolder? HeldBy = null);

/// <summary>A program opened in the stream that is still open after Playnite closed (CE3). For the person to read: whoever closes
/// it goes by its own list.</summary>
/// <param name="Process">The program.</param>
/// <param name="Name">What the person knows it by; for a store, <paramref name="Store"/> has the name to show.</param>
/// <param name="Store">Which store it is; null when it is none the app knows.</param>
/// <param name="Others">How many other programs the question is also about.</param>
/// <param name="Question">What the app waits for the person to answer; null when it asks nothing.</param>
public sealed record LiveHolder(ProcessIdentity Process, string Name, CurtainLauncher? Store = null, int Others = 0, LiveGameQuestion? Question = null);

/// <summary>What the app puts over Playnite and the game. Several can be up at once.</summary>
[Flags]
public enum LiveScreens
{
    None = 0,

    /// <summary>The curtain, also while it is pulled back for the person to deal with a store.</summary>
    Curtain = 1,

    /// <summary>The overlay, from the moment it is asked for until the game has the controller back.</summary>
    Overlay = 2,

    /// <summary>The card about closing the game or ending the session.</summary>
    CloseGameAlert = 4,

    /// <summary>The card or the icon that waits for the controller.</summary>
    ControllerWait = 8,
}

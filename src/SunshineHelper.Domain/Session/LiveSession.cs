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
}

/// <param name="Device">The device the stream goes to.</param>
/// <param name="Profile">The name of the profile it connected with.</param>
/// <param name="Applied">The profile is already on the screen.</param>
public sealed record LiveStreamFacts(string Device, string Profile, bool Applied = false);

/// <summary>What Playnite told about a game.</summary>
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
}

/// <summary>The picture Playnite sent, with the name of its game: another game never shows it.</summary>
public sealed record LiveGameCover(string Game, string Path);

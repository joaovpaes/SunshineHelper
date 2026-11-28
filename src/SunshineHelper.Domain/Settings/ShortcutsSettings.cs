namespace SunshineHelper.Domain.Settings;

/// <summary>One keyboard shortcut the overlay can send to the game (ADR 0015, PR H).</summary>
public sealed record KeyShortcut
{
    /// <summary>Stable id: the key of the factory name and of the Shortcuts screen's rows.</summary>
    public required string Id { get; init; }

    /// <summary>The name the user gave it; null means "the factory name for <see cref="Id"/>",
    /// which the interface shows in the language in use.</summary>
    public string? Name { get; init; }

    /// <summary>The keys, by name (see <c>KeyCatalog</c>): the modifiers and one main key.</summary>
    public IReadOnlyList<string> Keys { get; init; } = [];

    /// <summary>The keys as one line ("Alt + Tab"). A method, not a property, so it is not
    /// written to settings.json.</summary>
    public string KeysText() => string.Join(" + ", Keys);
}

/// <summary>
/// The shortcuts of the overlay's Shortcuts screen. Optional in settings.json: a file without
/// this section, or with <see cref="Items"/> null, uses the factory list, so the schema version
/// does not change. An empty list is the user's own choice (everything deleted) and is kept.
/// </summary>
public sealed record ShortcutsSettings
{
    /// <summary>Most shortcuts the list may have.</summary>
    public const int MaxItems = 30;

    /// <summary>Longest name a shortcut may have.</summary>
    public const int MaxNameLength = 40;

    /// <summary>Fewest keys in a shortcut.</summary>
    public const int MinKeys = 1;

    /// <summary>Most keys in a shortcut.</summary>
    public const int MaxKeys = 4;

    /// <summary>What a fresh install has (the list of the approved prototype): close the window,
    /// switch window, show the desktop and Escape.</summary>
    public static IReadOnlyList<KeyShortcut> FactoryDefaults { get; } =
    [
        new KeyShortcut { Id = "closeWindow", Keys = ["Alt", "F4"] },
        new KeyShortcut { Id = "switchWindow", Keys = ["Alt", "Tab"] },
        new KeyShortcut { Id = "desktop", Keys = ["Win", "D"] },
        new KeyShortcut { Id = "escape", Keys = ["Esc"] },
    ];

    /// <summary>The user's list; null means the factory list.</summary>
    public IReadOnlyList<KeyShortcut>? Items { get; init; }

    /// <summary>The list in use: the user's, or the factory one.</summary>
    public IReadOnlyList<KeyShortcut> Effective() => Items ?? FactoryDefaults;

    /// <summary>True while the list is the factory one (nothing was edited, added or deleted).</summary>
    public bool IsFactory() => Items is null;
}

using System.Globalization;
using SunshineHelper.Domain.Keyboard;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Shortcuts;

/// <summary>
/// The list operations behind the app's Shortcuts screen (docs/adr/0015-overlay-pelo-controle.md,
/// PR H2): build a shortcut from what the user picked, add or replace it, delete, reorder and tell
/// the factory list apart. Pure and without a window, so every rule is tested in the CI. Each
/// method returns a new list; the screen saves it as <see cref="ShortcutsSettings.Items"/>.
/// </summary>
public static class ShortcutsEditor
{
    /// <summary>The keys in the order a shortcut is written: Ctrl, Alt, Shift, Win, then the main key.</summary>
    public static IReadOnlyList<string> KeysFrom(bool ctrl, bool alt, bool shift, bool win, string? mainKey)
    {
        var keys = new List<string>(5);
        if (ctrl)
        {
            keys.Add("Ctrl");
        }

        if (alt)
        {
            keys.Add("Alt");
        }

        if (shift)
        {
            keys.Add("Shift");
        }

        if (win)
        {
            keys.Add("Win");
        }

        if (KeyCatalog.Canonical(mainKey) is { } main)
        {
            keys.Add(main);
        }

        return keys;
    }

    /// <summary>An id that no shortcut in the list uses yet ("custom1", "custom2"...).</summary>
    public static string NewId(IEnumerable<KeyShortcut> existing)
    {
        ArgumentNullException.ThrowIfNull(existing);

        var used = new HashSet<string>(existing.Select(shortcut => shortcut.Id), StringComparer.Ordinal);
        for (int number = 1; ; number++)
        {
            string id = string.Create(CultureInfo.InvariantCulture, $"custom{number}");
            if (!used.Contains(id))
            {
                return id;
            }
        }
    }

    /// <summary>Replaces the shortcut with the same id, or adds it at the end.</summary>
    public static IReadOnlyList<KeyShortcut> Upsert(IReadOnlyList<KeyShortcut> list, KeyShortcut shortcut)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(shortcut);

        var result = new List<KeyShortcut>(list);
        int index = result.FindIndex(item => string.Equals(item.Id, shortcut.Id, StringComparison.Ordinal));
        if (index >= 0)
        {
            result[index] = shortcut;
        }
        else
        {
            result.Add(shortcut);
        }

        return result;
    }

    /// <summary>The list without the shortcut of that id.</summary>
    public static IReadOnlyList<KeyShortcut> Remove(IReadOnlyList<KeyShortcut> list, string id)
    {
        ArgumentNullException.ThrowIfNull(list);

        return [.. list.Where(item => !string.Equals(item.Id, id, StringComparison.Ordinal))];
    }

    /// <summary>Moves the shortcut one place up (-1) or down (+1); stays put at the ends.</summary>
    public static IReadOnlyList<KeyShortcut> Move(IReadOnlyList<KeyShortcut> list, string id, int step)
    {
        ArgumentNullException.ThrowIfNull(list);

        var result = new List<KeyShortcut>(list);
        int index = result.FindIndex(item => string.Equals(item.Id, id, StringComparison.Ordinal));
        int target = index + step;
        if (index < 0 || target < 0 || target >= result.Count)
        {
            return result;
        }

        (result[index], result[target]) = (result[target], result[index]);
        return result;
    }

    /// <summary>The name to store: what the user typed, trimmed; null when blank and the shortcut is
    /// one of the factory ones (the screen then shows the factory name in the language in use).
    /// For any other shortcut a blank name is not allowed and the result is null with
    /// <paramref name="missing"/> true.</summary>
    public static string? NameToStore(string? typed, string id, out bool missing)
    {
        string trimmed = typed?.Trim() ?? string.Empty;
        if (trimmed.Length > 0)
        {
            missing = false;
            return trimmed;
        }

        missing = !ShortcutsSettings.FactoryDefaults.Any(factory => string.Equals(factory.Id, id, StringComparison.Ordinal));
        return null;
    }

    /// <summary>True when a shortcut with this id is one of the factory ones.</summary>
    public static bool IsFactoryId(string id) =>
        ShortcutsSettings.FactoryDefaults.Any(factory => string.Equals(factory.Id, id, StringComparison.Ordinal));
}

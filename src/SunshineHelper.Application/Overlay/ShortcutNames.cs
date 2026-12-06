using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Overlay;

/// <summary>The name a shortcut is shown with: the one the user gave, or the factory name of its
/// id in the language in use (<c>Shortcut.Factory.&lt;id&gt;</c>).</summary>
public static class ShortcutNames
{
    /// <param name="shortcut">The shortcut.</param>
    /// <param name="text">The text of a resource key in the current language (the key itself when missing).</param>
    public static string Of(KeyShortcut shortcut, Func<string, string> text)
    {
        if (shortcut.Name is { Length: > 0 } name)
        {
            return name;
        }

        string key = "Shortcut.Factory." + shortcut.Id;
        string found = text(key);
        return string.Equals(found, key, StringComparison.Ordinal) ? shortcut.Id : found;
    }
}

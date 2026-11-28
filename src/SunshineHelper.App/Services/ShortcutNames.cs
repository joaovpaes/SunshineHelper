using SunshineHelper.Domain.Settings;

namespace SunshineHelper.App.Services;

/// <summary>The name a shortcut is shown with: the one the user gave, or the factory name of its
/// id in the language in use (<c>Shortcut.Factory.&lt;id&gt;</c>).</summary>
internal static class ShortcutNames
{
    public static string Of(KeyShortcut shortcut)
    {
        if (shortcut.Name is { Length: > 0 } name)
        {
            return name;
        }

        string key = "Shortcut.Factory." + shortcut.Id;
        return System.Windows.Application.Current.TryFindResource(key) as string ?? shortcut.Id;
    }
}

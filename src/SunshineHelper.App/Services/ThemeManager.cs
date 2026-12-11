using System.IO;
using Microsoft.Win32;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.App.Services;

/// <summary>
/// Dark or light: the user's choice in General, or Windows when none (docs/adr/0005-casca-da-interface.md,
/// <see cref="ThemeResolver"/>). The overlay will always be dark; that is its own window's business.
/// </summary>
internal sealed class ThemeManager(DictionarySlot slot)
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    private string? _preference;

    /// <summary>Applies <paramref name="preference"/> (null follows Windows); no argument re-applies the last one.</summary>
    public void Apply(string? preference)
    {
        _preference = preference;
        Apply();
    }

    public void Apply()
    {
        string name = ThemeResolver.UsesLight(_preference, WindowsUsesLightTheme()) ? "Light" : "Dark";
        slot.Set(new Uri($"pack://application:,,,/SunshineHelper;component/Themes/Colors.{name}.xaml"));
    }

    private static bool WindowsUsesLightTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
            return key?.GetValue("AppsUseLightTheme") is int value && value != 0;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            // Dark is the design's default, and a theme that cannot be read is not worth
            // failing the window over.
            return false;
        }
    }
}

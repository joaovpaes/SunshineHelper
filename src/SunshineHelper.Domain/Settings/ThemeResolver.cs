namespace SunshineHelper.Domain.Settings;

/// <summary>
/// Picks light or dark for the app windows (E18k). Pure, so the rule is testable without
/// WPF: the user's choice in General wins; null (the "System" segment) or an unknown value
/// from a hand-edited file follows Windows.
/// </summary>
public static class ThemeResolver
{
    public const string Light = "light";

    public const string Dark = "dark";

    public static bool UsesLight(string? preference, bool windowsUsesLight)
    {
        if (string.Equals(preference, Light, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(preference, Dark, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return windowsUsesLight;
    }
}

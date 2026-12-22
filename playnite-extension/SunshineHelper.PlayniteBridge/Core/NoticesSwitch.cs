using System;
using System.IO;
using System.Text.RegularExpressions;

namespace SunshineHelper.PlayniteBridge;

/// <summary>
/// The app's switches the extension reads itself (<c>playnite.notices</c>, <c>playnite.rescueMenu</c>,
/// <c>playnite.holdStickCombo</c>), from its <c>settings.json</c>: the extension has no JSON reader (.NET Framework 4.6.2,
/// no library), so it looks for the key set to false. Like the app, a key the file does not mention takes the catalog's
/// default, which is on for all three since PV0 (2026-12-21); the app writes only the keys the person changed. Off when
/// the file is missing, empty or unreadable: the extension then behaves exactly as in E12a.
/// </summary>
internal static class NoticesSwitch
{
    public const string SettingsFileName = "settings.json";

    public static bool IsOn(string folder) => IsOn(folder, "playnite.notices");

    /// <summary>The same look for any switch of the app the extension reads (E12d: <c>playnite.rescueMenu</c>).</summary>
    public static bool IsOn(string folder, string key)
    {
        try
        {
            string path = Path.Combine(folder, SettingsFileName);
            FileInfo info = new(path);
            return info.Exists
                && info.Length > 0
                && info.Length <= 1_000_000
                && !Regex.IsMatch(File.ReadAllText(path), "\"" + Regex.Escape(key) + "\"\\s*:\\s*false", RegexOptions.CultureInvariant);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}

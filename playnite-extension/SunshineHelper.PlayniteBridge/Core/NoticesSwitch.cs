using System;
using System.IO;
using System.Text.RegularExpressions;

namespace SunshineHelper.PlayniteBridge;

/// <summary>
/// The app's <c>playnite.notices</c> switch (E12b), read from its <c>settings.json</c>: the extension has no JSON reader
/// (.NET Framework 4.6.2, no library), so it looks for the key set to true. Off when the file is missing, unreadable or
/// does not say so: the extension then behaves exactly as in E12a.
/// </summary>
internal static class NoticesSwitch
{
    public const string SettingsFileName = "settings.json";

    private static readonly Regex _on = new("\"playnite\\.notices\"\\s*:\\s*true", RegexOptions.CultureInvariant);

    public static bool IsOn(string folder)
    {
        try
        {
            string path = Path.Combine(folder, SettingsFileName);
            FileInfo info = new(path);
            return info.Exists && info.Length <= 1_000_000 && _on.IsMatch(File.ReadAllText(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}

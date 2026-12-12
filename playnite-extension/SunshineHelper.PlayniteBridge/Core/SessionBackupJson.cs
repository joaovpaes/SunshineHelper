using System.Globalization;
using System.Text.RegularExpressions;

namespace SunshineHelper.PlayniteBridge;

/// <summary>
/// <c>playnite-session-backup.json</c> (E12c): the person's Playnite options from before the session. Written and read
/// only by the extension, without a JSON library (.NET Framework 4.6.2): a fixed shape, and anything else is rejected,
/// so a damaged file is never applied.
/// </summary>
internal static class SessionBackupJson
{
    public const int SchemaVersion = 1;

    private static readonly Regex _shape = new(
        "^\\s*\\{\\s*\"schemaVersion\"\\s*:\\s*1\\s*,"
        + "\\s*\"minimizeAfterGameStartup\"\\s*:\\s*(?<minimize>true|false)\\s*,"
        + "\\s*\"afterGameClose\"\\s*:\\s*(?<close>[0-9])\\s*,"
        + "\\s*\"shutdownClients\"\\s*:\\s*(?<shutdown>true|false)\\s*\\}\\s*$",
        RegexOptions.CultureInvariant);

    public static string Write(SessionValues values) => string.Format(
        CultureInfo.InvariantCulture,
        "{{\"schemaVersion\":{0},\"minimizeAfterGameStartup\":{1},\"afterGameClose\":{2},\"shutdownClients\":{3}}}",
        SchemaVersion,
        values.MinimizeAfterGameStartup ? "true" : "false",
        values.AfterGameClose,
        values.ShutdownClients ? "true" : "false");

    public static SessionValues? TryParse(string? text)
    {
        if (text is null)
        {
            return null;
        }

        Match match = _shape.Match(text);
        if (!match.Success)
        {
            return null;
        }

        int close = match.Groups["close"].Value[0] - '0';
        return SessionValues.IsValidAfterGameClose(close)
            ? new SessionValues(match.Groups["minimize"].Value == "true", close, match.Groups["shutdown"].Value == "true")
            : null;
    }
}

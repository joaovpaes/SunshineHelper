using System.Text.RegularExpressions;

namespace SunshineHelper.Domain.Diagnostics;

/// <summary>
/// Removes what must never leave the PC from a line of text before it is written to the
/// app's own log or to a diagnostic report: IP addresses, MAC addresses, Sunshine's
/// <c>rikey</c> and <c>uniqueid</c>, e-mail addresses, Steam user IDs, and the Windows account name inside a
/// profile path.
/// Pure, so the rules are testable on their own.
/// </summary>
public static partial class LogRedactor
{
    public const string IpPlaceholder = "<ip>";
    public const string MacPlaceholder = "<mac>";
    public const string SecretPlaceholder = "<redacted>";
    public const string UserPlaceholder = "<user>";
    public const string MachinePlaceholder = "<pc>";
    public const string EmailPlaceholder = "<email>";
    public const string SteamIdPlaceholder = "<steamid>";

    /// <summary>Names shorter than this are left alone: hiding "an" would wreck the text.</summary>
    public const int MinNameLength = 3;

    public static string Redact(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        string result = SecretPattern().Replace(text, match => match.Groups["key"].Value + match.Groups["sep"].Value + SecretPlaceholder);
        result = EmailPattern().Replace(result, EmailPlaceholder);
        result = MacPattern().Replace(result, MacPlaceholder);
        result = Ipv4Pattern().Replace(result, IpPlaceholder);
        result = SteamIdPattern().Replace(result, SteamIdPlaceholder);
        result = SteamUserDataPattern().Replace(result, match => match.Groups["prefix"].Value + SteamIdPlaceholder);
        result = UserPathPattern().Replace(result, match => match.Groups["prefix"].Value + UserPlaceholder);
        return result;
    }

    /// <summary>
    /// <see cref="Redact(string?)"/> plus the PC's name and the Windows account name wherever
    /// they appear (not only inside a profile path). Used for diagnostic packages, which carry
    /// other programs' logs; the names come from the caller so the rule stays pure.
    /// </summary>
    public static string RedactNames(string? text, string? machineName, string? userName)
    {
        string result = Redact(text);
        result = ReplaceWord(result, machineName, MachinePlaceholder);
        return ReplaceWord(result, userName, UserPlaceholder);
    }

    /// <summary>
    /// How many placeholders a redacted text carries, by kind: what the user is told was
    /// hidden before sharing it. Counts what was hidden when the app wrote its log too.
    /// </summary>
    public static HiddenCounts CountHidden(string? text)
    {
        return new HiddenCounts(
            Count(IpPlaceholder),
            Count(MacPlaceholder),
            Count(SecretPlaceholder),
            Count(EmailPlaceholder),
            Count(UserPlaceholder),
            Count(MachinePlaceholder),
            Count(SteamIdPlaceholder));

        int Count(string placeholder) => text.AsSpan().Count(placeholder);
    }

    private static string ReplaceWord(string text, string? word, string placeholder) =>
        string.IsNullOrWhiteSpace(word) || word.Length < MinNameLength
            ? text
            : Regex.Replace(
                text,
                @"(?<![\p{L}\p{N}_])" + Regex.Escape(word) + @"(?![\p{L}\p{N}_])",
                placeholder,
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                TimeSpan.FromSeconds(1));

    [GeneratedRegex(@"(?<key>rikey|uniqueid|rikeyid|password|passwd|access_token|token|api_key|apikey|secret)(?<sep>\s*[=:]\s*|"":\s*""|\s+--\s+)[^\s&"",;]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SecretPattern();

    [GeneratedRegex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex EmailPattern();

    [GeneratedRegex(@"\b[0-9A-Fa-f]{2}([:-])(?:[0-9A-Fa-f]{2}\1){4}[0-9A-Fa-f]{2}\b", RegexOptions.CultureInvariant)]
    private static partial Regex MacPattern();

    [GeneratedRegex(@"\b(?:\d{1,3}\.){3}\d{1,3}\b", RegexOptions.CultureInvariant)]
    private static partial Regex Ipv4Pattern();

    // SteamID64 of a personal account (7656119..., 7656120...) or the bracketed SteamID3.
    [GeneratedRegex(@"(?<!\d)765(?:6119|6120)\d{10}(?!\d)|\[U:1:\d+\]", RegexOptions.CultureInvariant)]
    private static partial Regex SteamIdPattern();

    [GeneratedRegex(@"(?<prefix>Steam[\\/]+userdata[\\/]+)\d+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SteamUserDataPattern();

    [GeneratedRegex(@"(?<prefix>[A-Za-z]:[\\/]+Users[\\/]+)[^\\/""'\s]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UserPathPattern();
}

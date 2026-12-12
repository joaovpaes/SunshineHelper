namespace SunshineHelper.Domain.Transitions;

/// <summary>
/// The generated card of the curtain (source 4 of docs/adr/0060-identidade-visual.md): the initials of the name over a colour that
/// comes from the name, so the same game always has the same card. Never empty.
/// </summary>
public static class CurtainCardStyle
{
    /// <summary>How many card colours the theme has (<c>Brush.Card.1</c> to <c>Brush.Card.6</c>).</summary>
    public const int ColorCount = 6;

    public static string Initials(string? name)
    {
        var initials = (name ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(word => word.FirstOrDefault(char.IsLetterOrDigit))
            .Where(first => first != default)
            .Take(2)
            .Select(char.ToUpperInvariant)
            .ToArray();

        return initials.Length == 0 ? "?" : new string(initials);
    }

    /// <summary>0 to <see cref="ColorCount"/> - 1. FNV-1a of the name, stable between runs (string.GetHashCode is not).</summary>
    public static int ColorIndex(string? name)
    {
        uint hash = 2166136261;
        foreach (char c in (name ?? string.Empty).Trim().ToLowerInvariant())
        {
            hash = unchecked((hash ^ c) * 16777619);
        }

        return (int)(hash % ColorCount);
    }
}

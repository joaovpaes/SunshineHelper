using System.Text.Json;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>
/// E37c: the screens of today break some rules of the Sunrise DS (the remodel, E18 and E19, fixes them). The
/// count allowed per screen and rule is kept in <c>tests/ui/regras-baseline.json</c>: a count above it fails,
/// so no screen gets worse. With <c>SUNSHINEHELPER_UI_ACCEPT=1</c> the file keeps the lower of the old and the new
/// count (it never goes up by itself; a new screen or rule is written as found).
/// </summary>
internal static class RuleBaseline
{
    private static readonly JsonSerializerOptions _options = new() { WriteIndented = true };

    public static string FilePath => Path.Combine(ReferencePictures.RepositoryRoot, "tests", "ui", "regras-baseline.json");

    /// <summary>Returns null when no key is over its allowed count, otherwise the lines to show.</summary>
    public static string? Check(IReadOnlyDictionary<string, IReadOnlyList<string>> found)
    {
        var allowed = Load();
        if (ReferencePictures.Accepting)
        {
            Save(found, allowed);
            return null;
        }

        var lines = new List<string>();
        foreach (var (key, items) in found.OrderBy(f => f.Key, StringComparer.Ordinal))
        {
            int limit = allowed.GetValueOrDefault(key);
            if (items.Count > limit)
            {
                lines.Add($"{key}: {items.Count} found, {limit} allowed");
                lines.AddRange(items.Select(i => "    " + i));
            }
        }

        return lines.Count == 0 ? null : string.Join(Environment.NewLine, lines);
    }

    private static Dictionary<string, int> Load() =>
        File.Exists(FilePath)
            ? JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(FilePath)) ?? []
            : [];

    private static void Save(IReadOnlyDictionary<string, IReadOnlyList<string>> found, Dictionary<string, int> old)
    {
        var next = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var (key, items) in found)
        {
            if (items.Count > 0)
            {
                next[key] = old.TryGetValue(key, out int before) ? Math.Min(before, items.Count) : items.Count;
            }
        }

        File.WriteAllText(FilePath, JsonSerializer.Serialize(next, _options).ReplaceLineEndings("\n") + "\n");
    }
}

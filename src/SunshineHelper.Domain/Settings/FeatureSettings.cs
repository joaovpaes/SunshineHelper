namespace SunshineHelper.Domain.Settings;

/// <summary>
/// The release switches ("Recursos em teste", PC3, docs/adr/0039-processo-de-codigo.md):
/// each key is on or off. A key that is missing, or that this build does not know, counts as off,
/// so an old or hand-edited file never turns a feature on by accident. Optional in the file, so
/// older files load unchanged (no schema bump).
/// </summary>
public sealed record FeatureSettings
{
    public IReadOnlyDictionary<string, bool> Flags { get; init; } = new Dictionary<string, bool>();

    /// <summary>The value in the file; a missing key takes the catalog default (off for keys the catalog
    /// does not know, so a hand-edited file never turns on something unknown).</summary>
    public bool IsEnabled(string key) =>
        Flags.TryGetValue(key, out bool on) ? on : Features.FeatureCatalog.IsOnByDefault(key);

    /// <summary>A copy with <paramref name="key"/> set. Other keys, even ones this build does not
    /// know, are kept as they are.</summary>
    public FeatureSettings With(string key, bool enabled)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var flags = new Dictionary<string, bool>(Flags) { [key] = enabled };
        return this with { Flags = flags };
    }
}

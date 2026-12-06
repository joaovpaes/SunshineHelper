namespace SunshineHelper.Domain.Features;

/// <summary>One release switch the General screen can show. <see cref="TextKey"/> is the prefix of
/// the two UI strings (<c>TextKey.Name</c> and <c>TextKey.Hint</c>).</summary>
public sealed record FeatureDefinition(string Key, string TextKey);

/// <summary>The release switches this build ships with. Every key here must also have a line in
/// docs/interruptores.md (rule of the sh-padroes-codigo skill). Empty until the first feature
/// that changes behavior (Q2) arrives.</summary>
public static class FeatureCatalog
{
    public static IReadOnlyList<FeatureDefinition> All { get; } = [];
}

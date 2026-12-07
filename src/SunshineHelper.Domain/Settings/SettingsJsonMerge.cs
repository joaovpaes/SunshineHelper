using System.Text.Json.Nodes;

namespace SunshineHelper.Domain.Settings;

/// <summary>Keeps what this build does not know about when settings.json is written back
/// (a newer version, a hand edit): every property in the existing document that the new
/// one lacks is copied over, at any depth. Lists come only from the new document.</summary>
public static class SettingsJsonMerge
{
    public static JsonObject PreserveUnknown(JsonObject existing, JsonObject updated)
    {
        var result = (JsonObject)updated.DeepClone();
        Merge(existing, result);
        return result;
    }

    private static void Merge(JsonObject existing, JsonObject target)
    {
        foreach (var (name, existingValue) in existing)
        {
            if (!target.TryGetPropertyValue(name, out var targetValue))
            {
                target[name] = existingValue?.DeepClone();
            }
            else if (existingValue is JsonObject existingChild && targetValue is JsonObject targetChild)
            {
                Merge(existingChild, targetChild);
            }
        }
    }
}

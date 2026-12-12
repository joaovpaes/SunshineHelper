using System.Text.Json.Nodes;

namespace SunshineHelper.Domain.Settings;

/// <summary>Version 2 to 3: gives every profile the default curtain card
/// (docs/adr/0060-identidade-visual-icone-e-cartoes-da-cortina.md). A card already written stays.</summary>
public sealed class AddProfileCurtainMigration : ISettingsMigration
{
    public int FromVersion => 2;

    public JsonObject Migrate(JsonObject document)
    {
        var result = (JsonObject)document.DeepClone();
        result["schemaVersion"] = 3;

        if (result["profiles"] is JsonArray profiles)
        {
            foreach (var profile in profiles.OfType<JsonObject>())
            {
                profile["curtain"] ??= new JsonObject
                {
                    ["show"] = true,
                    ["kind"] = "icon",
                    ["iconId"] = ProfileCurtainSettings.DefaultIconId,
                    ["colorHex"] = ProfileCurtainSettings.DefaultColorHex,
                };
            }
        }

        return result;
    }
}

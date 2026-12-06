using System.Text.Json.Nodes;

namespace SunshineHelper.Domain.Settings;

/// <summary>Version 1 to 2: adds <c>controller.overlay.pauseExceptions</c> (empty) for the mandatory
/// pause behind <c>overlay.freezeFirst</c> (docs/adr/0029-congelar-antes-de-mostrar.md, addendum).
/// Anything the user already had in <c>controller</c> stays.</summary>
public sealed class AddPauseExceptionsMigration : ISettingsMigration
{
    public int FromVersion => 1;

    public JsonObject Migrate(JsonObject document)
    {
        var result = (JsonObject)document.DeepClone();
        result["schemaVersion"] = 2;

        if (result["controller"] is JsonObject controller && controller["overlay"] is JsonObject overlay)
        {
            overlay["pauseExceptions"] ??= new JsonArray();
        }

        return result;
    }
}

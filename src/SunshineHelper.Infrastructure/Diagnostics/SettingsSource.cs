using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Diagnostics;

namespace SunshineHelper.Infrastructure.Diagnostics;

/// <summary>
/// The app's own <c>settings.json</c> for the State section: one line per top-level key, read
/// as raw JSON (so fields this version does not know show up too), with the value of any key
/// that looks like a secret replaced. The whole package is redacted again afterwards (P11,
/// ADR 0038 adendo 2).
/// </summary>
public sealed class SettingsSource(string settingsPath) : IDiagnosticSource
{
    private const int MaxLineLength = 240;

    private static readonly string[] _secretWords =
        ["token", "secret", "passw", "rikey", "uniqueid", "apikey", "api_key", "credential", "auth"];

    private static readonly JsonSerializerOptions _compact = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public string Name => "settings";

    public Task<DiagnosticSourceResult> CollectAsync(DiagnosticWindow window, CancellationToken cancellationToken)
    {
        List<string> warnings = [];
        List<string> lines = [];

        string? text = File.Exists(settingsPath) ? DiagnosticFiles.ReadText(settingsPath) : null;
        if (text is null)
        {
            warnings.Add("settings.json is missing or unreadable");
        }
        else
        {
            try
            {
                if (JsonNode.Parse(text) is JsonObject root)
                {
                    foreach (var (key, value) in root)
                    {
                        lines.Add(Line(key, value));
                    }
                }
                else
                {
                    warnings.Add("settings.json is not a JSON object");
                }
            }
            catch (JsonException)
            {
                warnings.Add("settings.json is not valid JSON");
            }
        }

        return Task.FromResult(new DiagnosticSourceResult(Name) { HasLog = false, State = lines, Warnings = warnings });
    }

    private static string Line(string key, JsonNode? value)
    {
        string json = IsSecret(key)
            ? JsonValue.Create(LogRedactor.SecretPlaceholder).ToJsonString(_compact)
            : Hide(value)?.ToJsonString(_compact) ?? "null";
        string line = "settings.json " + key + ": " + json;
        return line.Length <= MaxLineLength ? line : line[..MaxLineLength] + "…";
    }

    // Replaces, in place, the value of every secret-looking key below this node.
    private static JsonNode? Hide(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (string key in obj.Select(pair => pair.Key).ToList())
                {
                    if (IsSecret(key))
                    {
                        obj[key] = JsonValue.Create(LogRedactor.SecretPlaceholder);
                    }
                    else
                    {
                        Hide(obj[key]);
                    }
                }

                break;
            case JsonArray array:
                foreach (var item in array)
                {
                    Hide(item);
                }

                break;
        }

        return node;
    }

    private static bool IsSecret(string key) =>
        _secretWords.Any(word => key.Contains(word, StringComparison.OrdinalIgnoreCase));
}

using System.Text;
using System.Text.Json;

namespace SunshineHelper.Application.Playnite;

/// <summary>
/// What the Playnite extension writes when a game starts
/// (docs/adr/0022-nome-do-jogo-pela-extensao-do-playnite.md). It is data from another
/// program: it is only ever shown, never used to decide what is closed, paused or protected.
/// </summary>
public sealed record PlayniteGameRecord(string Name, int ProcessId, string InstallDirectory, DateTimeOffset StartedAt, string Source = "", string CoverPath = "")
{
    /// <summary>The file the extension writes, in the app's data folder.</summary>
    public const string FileName = "playnite-game.json";

    /// <summary>Bigger than this is not what the extension writes: ignored.</summary>
    public const int MaxBytes = 4096;

    /// <summary>Longest name shown (the rest is cut).</summary>
    public const int MaxNameLength = 80;

    /// <summary>Parses the file's text. Null when it is not a record this app understands
    /// (a <c>schemaVersion</c> other than 1 or 2, no name, broken JSON, too big).</summary>
    public static PlayniteGameRecord? TryParse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json) || Encoding.UTF8.GetByteCount(json) > MaxBytes)
        {
            return null;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(json.TrimStart('﻿'));
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("schemaVersion", out JsonElement version)
                || version.ValueKind != JsonValueKind.Number
                || !version.TryGetInt32(out int schema)
                || schema is not (1 or 2))
            {
                return null;
            }

            string name = CleanName(Text(root, "name"));
            if (name.Length == 0)
            {
                return null;
            }

            int processId = root.TryGetProperty("processId", out JsonElement id) && id.ValueKind == JsonValueKind.Number && id.TryGetInt32(out int parsedId)
                ? parsedId
                : 0;
            DateTimeOffset startedAt = root.TryGetProperty("startedAt", out JsonElement at)
                && at.ValueKind == JsonValueKind.String
                && DateTimeOffset.TryParse(at.GetString(), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out DateTimeOffset parsedAt)
                    ? parsedAt
                    : DateTimeOffset.MinValue;
            return new PlayniteGameRecord(name, Math.Max(processId, 0), Text(root, "installDirectory").Trim(), startedAt, CleanName(Text(root, "source")), CleanPath(Text(root, "coverPath")));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Longest cover path kept; a longer one is not a path the extension wrote: no cover.</summary>
    public const int MaxPathLength = 520;

    /// <summary>A file path from the other program: no control characters, trimmed; empty when too long. Only
    /// shown, never used to decide what is closed (the cover is read by the curtain, E23).</summary>
    public static string CleanPath(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        string text = new([.. value.Where(c => !char.IsControl(c))]);
        text = text.Trim();
        return text.Length > MaxPathLength ? string.Empty : text;
    }

    /// <summary>No control characters, trimmed, cut at <see cref="MaxNameLength"/>.</summary>
    public static string CleanName(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var clean = new StringBuilder(value.Length);
        foreach (char c in value)
        {
            if (!char.IsControl(c))
            {
                clean.Append(c);
            }
        }

        string text = clean.ToString().Trim();
        return text.Length > MaxNameLength ? text[..MaxNameLength].TrimEnd() : text;
    }

    private static string Text(JsonElement root, string property) =>
        root.TryGetProperty(property, out JsonElement value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty
            : string.Empty;
}

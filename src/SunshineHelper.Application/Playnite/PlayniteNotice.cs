using System.Text;
using System.Text.Json;

namespace SunshineHelper.Application.Playnite;

/// <summary>What the extension tells the app about a game's life (E12b, docs/adr/0035-extensao-do-playnite-em-csharp.md).</summary>
public enum PlayniteNoticeKind
{
    /// <summary>Play was clicked; Playnite has not left the screen yet.</summary>
    Starting,

    /// <summary>The start did not happen.</summary>
    Cancelled,

    /// <summary>The game ended.</summary>
    Stopped,
}

/// <summary>The extension's notice file, watched by a file system event, never by a loop (P13).</summary>
public interface IPlayniteNoticeSource
{
    /// <summary>The file's text, or null when there is none, it is too big or it cannot be read. Never throws.</summary>
    string? Read();

    /// <summary>Calls <paramref name="changed"/> (on a background thread) when the file is written.</summary>
    IDisposable Watch(Action changed);
}

/// <summary>
/// The last notice in <c>playnite-event.json</c>. Data from another program: only shown (the curtain, the overlay),
/// never used to decide what is closed, paused or protected. Written only with the <c>playnite.notices</c> switch on.
/// </summary>
public sealed record PlayniteNotice(PlayniteNoticeKind Kind, string Name, string InstallDirectory, string Source, string CoverPath, DateTimeOffset At)
{
    public const string FileName = "playnite-event.json";

    public const int MaxBytes = 4096;

    /// <summary>Null when it is not a notice this app understands (other <c>schemaVersion</c>, unknown event, no name,
    /// broken JSON, too big).</summary>
    public static PlayniteNotice? TryParse(string? json)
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
                || schema != 1)
            {
                return null;
            }

            PlayniteNoticeKind? kind = Text(root, "event") switch
            {
                "starting" => PlayniteNoticeKind.Starting,
                "cancelled" => PlayniteNoticeKind.Cancelled,
                "stopped" => PlayniteNoticeKind.Stopped,
                _ => null,
            };
            string name = PlayniteGameRecord.CleanName(Text(root, "name"));
            if (kind is null || name.Length == 0)
            {
                return null;
            }

            DateTimeOffset at = DateTimeOffset.TryParse(
                Text(root, "at"),
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal,
                out DateTimeOffset parsed)
                    ? parsed
                    : DateTimeOffset.MinValue;
            return new PlayniteNotice(
                kind.Value,
                name,
                Text(root, "installDirectory").Trim(),
                PlayniteGameRecord.CleanName(Text(root, "source")),
                PlayniteGameRecord.CleanPath(Text(root, "coverPath")),
                at);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string Text(JsonElement root, string property) =>
        root.TryGetProperty(property, out JsonElement value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty
            : string.Empty;
}

using System.Globalization;
using System.Text.Json;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Infrastructure.Audio;

namespace SunshineHelper.Infrastructure.Playnite;

/// <summary><c>playnite-rescue.json</c> in the app's data folder (E12d): the Playnite extension drops it, this reads
/// <c>{"schemaVersion":1,"at":"…"}</c> and deletes it. A file that is too big, broken or of another version counts as
/// no request (still deleted): the content only says when, never what to do.</summary>
public sealed class FilePlayniteRescueRequest : IPlayniteRescueRequest
{
    public const string FileName = "playnite-rescue.json";

    private const int MaxBytes = 1024;

    private readonly string _path;

    public FilePlayniteRescueRequest(string? path = null)
    {
        _path = path ?? Path.Combine(FilePlayniteMuteNote.DataFolder(), FileName);
    }

    public DateTimeOffset? Take()
    {
        string? text = ReadText();
        try
        {
            File.Delete(_path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null; // Still there: not run twice for the same file.
        }

        return text is null ? null : Parse(text);
    }

    public IDisposable Watch(Action changed)
    {
        ArgumentNullException.ThrowIfNull(changed);
        string folder = Path.GetDirectoryName(_path)!;
        Directory.CreateDirectory(folder);
        var watcher = new FileSystemWatcher(folder, Path.GetFileName(_path))
        {
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime,
        };
        watcher.Created += (_, _) => changed();
        watcher.Renamed += (_, _) => changed();
        watcher.EnableRaisingEvents = true;
        return watcher;
    }

    /// <summary>The "at" of a request of schema 1; null for anything else.</summary>
    public static DateTimeOffset? Parse(string text)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(text);
            JsonElement root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("schemaVersion", out JsonElement version)
                || version.ValueKind != JsonValueKind.Number
                || version.GetInt32() != 1
                || !root.TryGetProperty("at", out JsonElement at)
                || at.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            return DateTimeOffset.TryParse(at.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset when)
                ? when
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private string? ReadText()
    {
        try
        {
            var info = new FileInfo(_path);
            if (!info.Exists || info.Length > MaxBytes)
            {
                return null;
            }

            using var stream = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}

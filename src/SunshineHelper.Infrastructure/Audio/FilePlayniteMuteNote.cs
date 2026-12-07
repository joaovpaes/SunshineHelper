using SunshineHelper.Application.Audio;

namespace SunshineHelper.Infrastructure.Audio;

/// <summary>The note <c>playnite-audio-muted.json</c> in the app's data folder (docs/adr/0063).</summary>
public sealed class FilePlayniteMuteNote : IPlayniteMuteNote
{
    public const string FileName = "playnite-audio-muted.json";

    private readonly string _path;
    private readonly TimeProvider _time;

    public FilePlayniteMuteNote(string? path = null, TimeProvider? time = null)
    {
        _path = path ?? Path.Combine(DataFolder(), FileName);
        _time = time ?? TimeProvider.System;
    }

    public static string DataFolder() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SunshineHelper");

    public bool Exists() => File.Exists(_path);

    public void Write()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        string temp = _path + ".tmp";
        File.WriteAllText(temp, $"{{\"schemaVersion\":1,\"mutedAt\":\"{_time.GetUtcNow():O}\"}}");
        File.Move(temp, _path, overwrite: true);
    }

    public void Delete()
    {
        try
        {
            File.Delete(_path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Left for the next recovery; the note only ever causes an unmute attempt.
        }
    }
}

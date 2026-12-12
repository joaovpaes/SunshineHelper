using SunshineHelper.Application.Playnite;
using SunshineHelper.Infrastructure.Audio;

namespace SunshineHelper.Infrastructure.Playnite;

/// <summary><c>playnite-session.json</c> in the app's data folder (E12c): the Playnite extension watches it. Its
/// content is only a marker; the extension decides by whether the file exists.</summary>
public sealed class FilePlayniteSessionRequest : IPlayniteSessionRequest
{
    public const string FileName = "playnite-session.json";

    private readonly string _path;
    private readonly TimeProvider _time;

    public FilePlayniteSessionRequest(string? path = null, TimeProvider? time = null)
    {
        _path = path ?? Path.Combine(FilePlayniteMuteNote.DataFolder(), FileName);
        _time = time ?? TimeProvider.System;
    }

    public bool Write()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            string temp = _path + ".tmp";
            File.WriteAllText(temp, $"{{\"schemaVersion\":1,\"startedAt\":\"{_time.GetUtcNow():O}\"}}");
            File.Move(temp, _path, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public bool Delete()
    {
        try
        {
            File.Delete(_path);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return !File.Exists(_path);
        }
    }
}

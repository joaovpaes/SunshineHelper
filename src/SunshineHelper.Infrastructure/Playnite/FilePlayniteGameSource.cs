using SunshineHelper.Application.Playnite;

namespace SunshineHelper.Infrastructure.Playnite;

/// <summary>Reads the file the Playnite extension writes
/// (docs/adr/0022-nome-do-jogo-pela-extensao-do-playnite.md). Read-only: the app never writes it.</summary>
public sealed class FilePlayniteGameSource : IPlayniteGameSource
{
    private readonly string _path;

    public FilePlayniteGameSource(string? path = null)
    {
        _path = path ?? DefaultPath();
    }

    public static string DefaultPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SunshineHelper",
        PlayniteGameRecord.FileName);

    public string? Read()
    {
        try
        {
            var info = new FileInfo(_path);
            if (!info.Exists || info.Length > PlayniteGameRecord.MaxBytes)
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

using System;
using System.IO;
using System.Text;

namespace SunshineHelper.PlayniteBridge;

/// <summary>
/// The only files the extension touches, all in SunshineHelper's data folder. A disk error is swallowed and reported as
/// <c>false</c>: the extension runs inside Playnite and must never get in its way.
/// </summary>
internal sealed class BridgeFiles
{
    /// <summary>The record of the running game (<c>PlayniteGameRecord.FileName</c> in the app).</summary>
    public const string GameFileName = "playnite-game.json";

    /// <summary>The last notice (starting, cancelled, stopped), written only with the notices switch on (E12b).</summary>
    public const string NoticeFileName = "playnite-event.json";

    /// <summary>Leftover note of version 0.2.0 of the script: deleted, the music setting itself is never touched.</summary>
    public const string OldMusicNoteName = "playnite-music-muted.json";

    /// <summary>Written by the app while a stream session is on and deleted at its end (E12c): the extension then sets
    /// Playnite's session options and puts them back.</summary>
    public const string SessionFileName = "playnite-session.json";

    /// <summary>The person's Playnite options from before the session (E12c), kept until they are back.</summary>
    public const string SessionBackupFileName = "playnite-session-backup.json";

    /// <summary>The request of the menu item "Restore the PC" (E12d): the app, if it is open, does its "Restore now".</summary>
    public const string RescueFileName = "playnite-rescue.json";

    private readonly string _folder;

    public BridgeFiles(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
        {
            throw new ArgumentException("The folder is required.", nameof(folder));
        }

        _folder = folder;
    }

    /// <summary><c>%LOCALAPPDATA%\SunshineHelper</c>, the app's data folder.</summary>
    public static string DefaultFolder() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SunshineHelper");

    /// <summary>Writes <paramref name="text"/> to a temporary file and moves it in place, so the app never reads half
    /// of it.</summary>
    public bool Write(string name, string text)
    {
        string path = Path.Combine(_folder, name);
        string temp = path + ".tmp";
        try
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(temp, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            if (File.Exists(path))
            {
                File.Replace(temp, path, destinationBackupFileName: null);
            }
            else
            {
                File.Move(temp, path);
            }

            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public bool Exists(string name) => File.Exists(Path.Combine(_folder, name));

    /// <summary>The file's text, or null when it is missing, unreadable or larger than any file the bridge writes.</summary>
    public string? Read(string name)
    {
        try
        {
            FileInfo info = new(Path.Combine(_folder, name));
            return info.Exists && info.Length <= 64 * 1024 ? File.ReadAllText(info.FullName) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public bool Delete(string name)
    {
        try
        {
            File.Delete(Path.Combine(_folder, name));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}

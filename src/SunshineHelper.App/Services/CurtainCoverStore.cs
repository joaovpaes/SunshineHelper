using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.App.Services;

/// <summary>
/// The curtain's cache of pictures (E23e), in <c>cache\capas</c>: a reduced copy of Playnite's cover, or the icon of the game's
/// program. Everything can be deleted at any time. In the app rather than the infrastructure because it reads images with WPF.
/// The log never carries a path (it has the Windows user name).
/// </summary>
internal sealed class CurtainCoverStore : ICurtainCovers
{
    /// <summary>A larger original is not a cover.</summary>
    private const long MaxOriginalBytes = 32 * 1024 * 1024;
    private const int JpegQuality = 85;
    private const int IconSize = 256;

    private readonly string _folder;
    private readonly IDiagnosticLog _log;
    private readonly TimeSpan _wait;
    private readonly string? _cards;

    public CurtainCoverStore(string folder, IDiagnosticLog log, TimeSpan? wait = null, string? cards = null)
    {
        _cards = cards;
        _folder = folder;
        _log = log;
        _wait = wait ?? TimeSpan.FromMilliseconds(150);
    }

    public CurtainCover Pick(string game, string coverPath, int processId)
    {
        Task<CurtainCover> work = Task.Run(() => Find(game, coverPath, processId));

        // The curtain cannot wait for an await: it has to be drawn now. A bounded wait on a pool thread; what is late
        // still ends up in the cache for the next time.
        return work.Wait(_wait) ? work.GetAwaiter().GetResult() : CurtainCover.Generated;
    }

    public string? CardImage(string fileName)
    {
        // A name, never a path: the settings file can be edited by hand.
        if (_cards is null || Path.GetFileName(fileName) != fileName)
        {
            return null;
        }

        string path = Path.Combine(_cards, fileName);
        return File.Exists(path) ? path : null;
    }

    /// <summary>Keeps a reduced copy of the picture the user chose for a card; null when it cannot be used. The copies of the
    /// cards are the user's own, never trimmed by the cache's limit.</summary>
    public string? ImportCard(string path) => _cards is null ? null : Safe(() =>
    {
        var original = new FileInfo(path);
        if (!original.Exists || original.Length > CurtainCoverRule.MaxCardBytes)
        {
            return null;
        }

        string name = CurtainCoverRule.CoverName(path, original.LastWriteTimeUtc, original.Length);
        Write(new JpegBitmapEncoder { QualityLevel = JpegQuality }, Reduce(path), Path.Combine(_cards, name));
        return name;
    }, worthTrying: true);

    public void KeepIcon(string game, int processId) =>
        Task.Run(() => Icon(game, processId)).Observe(_log, "curtain", "keep the icon of the game");

    private CurtainCover Find(string game, string coverPath, int processId) =>
        Cover(coverPath) is { } cover ? new(CurtainCoverSource.Playnite, cover)
        : Icon(game, processId) is { } icon ? new(CurtainCoverSource.Icon, icon)
        : CurtainCover.Generated;

    private string? Cover(string coverPath) => Safe(() =>
    {
        var original = new FileInfo(coverPath);
        if (!original.Exists || original.Length > MaxOriginalBytes)
        {
            return null;
        }

        string copy = Path.Combine(_folder, CurtainCoverRule.CoverName(coverPath, original.LastWriteTimeUtc, original.Length));
        if (!File.Exists(copy))
        {
            Save(new JpegBitmapEncoder { QualityLevel = JpegQuality }, Reduce(coverPath), copy);
        }

        return copy;
    }, coverPath.Length > 0);

    private string? Icon(string game, int processId) => Safe(() =>
    {
        string copy = Path.Combine(_folder, CurtainCoverRule.IconName(game));
        if (File.Exists(copy))
        {
            return copy;
        }

        if (processId <= 0)
        {
            return null;
        }

        using Process process = Process.GetProcessById(processId);
        if (process.MainModule?.FileName is not { } program
            || System.Drawing.Icon.ExtractIcon(program, 0, IconSize) is not { } icon)
        {
            return null;
        }

        using (icon)
        {
            Save(new PngBitmapEncoder(), Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()), copy);
        }

        return copy;
    }, game.Length > 0);

    /// <summary>The 3:4 middle of the picture, decoded no larger than needed.</summary>
    private static CroppedBitmap Reduce(string path)
    {
        using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        BitmapFrame header = BitmapFrame.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
        (int width, int height) = CurtainCoverRule.Fill(header.PixelWidth, header.PixelHeight);
        stream.Position = 0;

        var picture = new BitmapImage();
        picture.BeginInit();
        picture.CacheOption = BitmapCacheOption.OnLoad;
        picture.StreamSource = stream;
        picture.DecodePixelWidth = width;
        picture.DecodePixelHeight = height;
        picture.EndInit();

        return new CroppedBitmap(picture, new Int32Rect(
            (picture.PixelWidth - CurtainCoverRule.CopyWidth) / 2,
            (picture.PixelHeight - CurtainCoverRule.CopyHeight) / 2,
            CurtainCoverRule.CopyWidth,
            CurtainCoverRule.CopyHeight));
    }

    private void Save(BitmapEncoder encoder, BitmapSource picture, string copy)
    {
        Write(encoder, picture, copy);
        Trim();
    }

    private static void Write(BitmapEncoder encoder, BitmapSource picture, string copy)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
        encoder.Frames.Add(BitmapFrame.Create(picture));
        string half = copy + "." + Environment.CurrentManagedThreadId + ".tmp";
        using (FileStream stream = File.Create(half))
        {
            encoder.Save(stream);
        }

        File.Move(half, copy, overwrite: true);
    }

    private void Trim()
    {
        IEnumerable<CurtainCacheFile> files = new DirectoryInfo(_folder).GetFiles()
            .Select(file => new CurtainCacheFile(file.Name, file.Length, file.LastWriteTimeUtc));
        foreach (string name in CurtainCoverRule.ToDiscard(files, CurtainCoverRule.CacheLimit))
        {
            File.Delete(Path.Combine(_folder, name));
        }
    }

    /// <summary>A picture that cannot be read is only a missing picture.</summary>
    private string? Safe(Func<string?> find, bool worthTrying)
    {
        if (!worthTrying)
        {
            return null;
        }

        try
        {
            return find();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException
            or InvalidOperationException or FormatException or OverflowException or Win32Exception or ExternalException)
        {
            _log.Write(DiagnosticLevel.Warning, "curtain", DiagnosticEvents.CurtainCover, "capa: could not be read (" + ex.GetType().Name + ")");
            return null;
        }
    }
}

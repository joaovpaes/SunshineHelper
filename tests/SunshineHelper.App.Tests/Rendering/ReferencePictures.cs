using System.Windows.Media.Imaging;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>
/// E37b (ADR 0048): the reference pictures of the screens, in <c>tests/ui/referencias/&lt;screen&gt;-&lt;theme&gt;-&lt;dpi&gt;.png</c>.
/// A picture passes when few pixels differ and the differing ones differ little (the small tolerance absorbs the way
/// two machines smooth the edges of the letters). On a failure the new picture and the difference are written to
/// <c>TestResults/ui-diff</c>, which the CI uploads. With <c>SUNSHINEHELPER_UI_ACCEPT=1</c> the references are rewritten
/// (this is what <c>tools/aceitar_visual.ps1</c> does, after the author approves).
/// </summary>
internal static class ReferencePictures
{
    /// <summary>Largest difference of a colour channel (0 to 255) that still counts as the same pixel.</summary>
    public const int ChannelTolerance = 24;

    /// <summary>Share of pixels allowed to differ beyond the channel tolerance.</summary>
    public const double PixelShareTolerance = 0.002;

    public static string RepositoryRoot { get; } = FindRoot();

    public static string ReferenceFolder => Path.Combine(RepositoryRoot, "tests", "ui", "referencias");

    public static string DiffFolder => Path.Combine(RepositoryRoot, "TestResults", "ui-diff");

    public static bool Accepting => Environment.GetEnvironmentVariable("SUNSHINEHELPER_UI_ACCEPT") == "1";

    /// <summary>Returns null when the picture matches its reference, otherwise one line saying why.</summary>
    public static string? Compare(string name, BitmapSource actual)
    {
        string path = Path.Combine(ReferenceFolder, name + ".png");
        if (Accepting)
        {
            Directory.CreateDirectory(ReferenceFolder);
            Save(actual, path);
            return null;
        }

        if (!File.Exists(path))
        {
            Save(actual, Path.Combine(DiffFolder, name + ".novo.png"));
            return $"{name}: no reference picture (new picture saved in TestResults/ui-diff)";
        }

        var reference = Load(path);
        if (reference.PixelWidth != actual.PixelWidth || reference.PixelHeight != actual.PixelHeight)
        {
            Save(actual, Path.Combine(DiffFolder, name + ".novo.png"));
            return $"{name}: size {actual.PixelWidth}x{actual.PixelHeight}, reference {reference.PixelWidth}x{reference.PixelHeight}";
        }

        byte[] a = Pixels(actual);
        byte[] r = Pixels(reference);
        var diff = new byte[a.Length];
        int different = 0;
        for (int i = 0; i + 3 < a.Length; i += 4)
        {
            int worst = Math.Max(Math.Max(Math.Abs(a[i] - r[i]), Math.Abs(a[i + 1] - r[i + 1])), Math.Abs(a[i + 2] - r[i + 2]));
            if (worst > ChannelTolerance)
            {
                different++;
                diff[i + 2] = 255;
                diff[i + 3] = 255;
            }
            else
            {
                diff[i] = diff[i + 1] = diff[i + 2] = (byte)(r[i + 1] / 4);
                diff[i + 3] = 255;
            }
        }

        double share = (double)different / (a.Length / 4);
        if (share <= PixelShareTolerance)
        {
            return null;
        }

        Save(actual, Path.Combine(DiffFolder, name + ".novo.png"));
        Save(BitmapSource.Create(actual.PixelWidth, actual.PixelHeight, 96, 96, System.Windows.Media.PixelFormats.Pbgra32, null, diff, actual.PixelWidth * 4), Path.Combine(DiffFolder, name + ".diferenca.png"));
        return $"{name}: {share:P2} of the pixels differ (limit {PixelShareTolerance:P2})";
    }

    public static byte[] Pixels(BitmapSource bitmap)
    {
        var converted = new FormatConvertedBitmap(bitmap, System.Windows.Media.PixelFormats.Pbgra32, null, 0);
        int stride = converted.PixelWidth * 4;
        var bytes = new byte[stride * converted.PixelHeight];
        converted.CopyPixels(bytes, stride, 0);
        return bytes;
    }

    private static BitmapFrame Load(string path)
    {
        using var stream = File.OpenRead(path);
        var decoder = new PngBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        frame.Freeze();
        return frame;
    }

    private static void Save(BitmapSource bitmap, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(path);
        encoder.Save(stream);
    }

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "SunshineHelper.sln")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("SunshineHelper.sln not found above " + AppContext.BaseDirectory);
    }
}

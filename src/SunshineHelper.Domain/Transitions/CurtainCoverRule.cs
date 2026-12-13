using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace SunshineHelper.Domain.Transitions;

/// <summary>Where the picture of a game's card came from, in the order they are tried (docs/adr/0060-identidade-visual.md). The
/// launcher's art (source 2) waits for spike S3.</summary>
public enum CurtainCoverSource
{
    Playnite,
    Icon,
    Generated,
}

/// <param name="Name">The file in the cache folder.</param>
public sealed record CurtainCacheFile(string Name, long Length, DateTime WrittenUtc);

/// <summary>The reduced, disposable copies of the covers (E23e): their names, their size and which ones go first.</summary>
public static class CurtainCoverRule
{
    /// <summary>The 3:4 copy kept in the cache.</summary>
    public const int CopyWidth = 480;

    public const int CopyHeight = 640;

    public const long CacheLimit = 50L * 1024 * 1024;

    /// <summary>The largest picture the user may choose for a profile's card.</summary>
    public const long MaxCardBytes = 8L * 1024 * 1024;

    /// <summary>A new date or size of the original gives a new copy.</summary>
    public static string CoverName(string path, DateTime writtenUtc, long length)
    {
        ArgumentNullException.ThrowIfNull(path);
        return Hash(string.Create(CultureInfo.InvariantCulture, $"{path.ToUpperInvariant()}|{writtenUtc.Ticks}|{length}")) + ".jpg";
    }

    /// <summary>The icon is only known while the game runs, so it is found again by the game's name.</summary>
    public static string IconName(string game)
    {
        ArgumentNullException.ThrowIfNull(game);
        return Hash("icon|" + game.Trim().ToUpperInvariant()) + ".png";
    }

    /// <summary>The size a picture is scaled to so that it fills the card; what is left over is cut evenly.</summary>
    public static (int Width, int Height) Fill(int width, int height)
    {
        double scale = Math.Max((double)CopyWidth / width, (double)CopyHeight / height);
        return (Math.Max(CopyWidth, (int)Math.Round(width * scale)), Math.Max(CopyHeight, (int)Math.Round(height * scale)));
    }

    /// <summary>The oldest files to delete so that the rest fits <paramref name="limit"/>.</summary>
    public static IReadOnlyList<string> ToDiscard(IEnumerable<CurtainCacheFile> files, long limit)
    {
        var all = files.OrderBy(file => file.WrittenUtc).ToList();
        long total = all.Sum(file => file.Length);
        var gone = new List<string>();
        foreach (CurtainCacheFile file in all)
        {
            if (total <= limit)
            {
                break;
            }

            total -= file.Length;
            gone.Add(file.Name);
        }

        return gone;
    }

    private static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)), 0, 16);
}

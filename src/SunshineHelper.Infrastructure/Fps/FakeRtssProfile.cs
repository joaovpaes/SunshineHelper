using System.Globalization;

namespace SunshineHelper.Infrastructure.Fps;

/// <summary>
/// Stand-in for RTSS's global profile, used only when <see cref="RtssInstallLocator.FakeDirectoryVariable"/>
/// is set (tests on the CI runner, which has no RTSS). The limit lives in
/// <c>Profiles\Global</c> as one <c>FramerateLimit=N</c> line, the same file the real permission
/// check looks at, so the permission paths run unchanged.
/// </summary>
internal static class FakeRtssProfile
{
    private const string Prefix = "FramerateLimit=";

    /// <summary>The stored limit; 0 ("no limit", RTSS's own default) when the file or line is missing.</summary>
    public static int Read(string directory)
    {
        string path = RtssProfileAccess.GlobalProfilePath(directory);
        if (!File.Exists(path))
        {
            return 0;
        }

        foreach (string line in File.ReadAllLines(path))
        {
            if (line.StartsWith(Prefix, StringComparison.Ordinal)
                && int.TryParse(line.AsSpan(Prefix.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
            {
                return value;
            }
        }

        return 0;
    }

    /// <summary>False when the file cannot be written (what a denied <c>SaveProfile</c> looks like).</summary>
    public static bool Write(string directory, int value)
    {
        string path = RtssProfileAccess.GlobalProfilePath(directory);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, Prefix + value.ToString(CultureInfo.InvariantCulture) + Environment.NewLine);
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return false;
        }
    }
}

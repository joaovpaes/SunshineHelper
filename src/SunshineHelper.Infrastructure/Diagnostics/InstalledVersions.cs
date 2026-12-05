using System.Diagnostics;
using System.Runtime.InteropServices;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Infrastructure.Fps;

namespace SunshineHelper.Infrastructure.Diagnostics;

/// <summary>The versions of .NET and of the programs the app works with, read from their files.</summary>
public static class InstalledVersions
{
    /// <param name="sunshineLogPath">The log the user configured: <c>sunshine.exe</c> is one folder above it.</param>
    public static IReadOnlyList<ProgramVersion> Read(string? sunshineLogPath)
    {
        string? sunshine = string.IsNullOrWhiteSpace(sunshineLogPath)
            ? null
            : Path.GetDirectoryName(Path.GetDirectoryName(sunshineLogPath));
        string? rtss = RtssInstallLocator.FindInstallDirectory();

        return
        [
            new ProgramVersion(".NET", RuntimeInformation.FrameworkDescription),
            new ProgramVersion("Sunshine", OfFile(sunshine is null ? null : Path.Combine(sunshine, "sunshine.exe"))),
            new ProgramVersion("RTSS", OfFile(rtss is null ? null : Path.Combine(rtss, "RTSS.exe"))),
        ];
    }

    /// <summary>The version written in a program or driver file; null when there is none.</summary>
    public static string? OfFile(string? path)
    {
        if (path is null || !File.Exists(path))
        {
            return null;
        }

        try
        {
            var info = FileVersionInfo.GetVersionInfo(path);
            return string.IsNullOrWhiteSpace(info.ProductVersion) ? info.FileVersion : info.ProductVersion;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}

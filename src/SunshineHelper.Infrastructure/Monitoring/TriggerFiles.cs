using SunshineHelper.Application.Monitoring;
using SunshineHelper.Infrastructure.Diagnostics;

namespace SunshineHelper.Infrastructure.Monitoring;

/// <inheritdoc cref="ITriggerFiles"/>
public sealed class TriggerFiles : ITriggerFiles
{
    public string? ReadText(string path) => DiagnosticFiles.ReadText(path);

    public bool IsGone(string path)
    {
        try
        {
            // Attributes only: the file is never opened.
            _ = File.GetAttributes(path);
            return false;
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }
}

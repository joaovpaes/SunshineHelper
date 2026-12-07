using System.Text;
using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.Infrastructure.Diagnostics;

/// <summary>
/// Keeps the evidence of "Mark problem" under <c>%LOCALAPPDATA%\SunshineHelper\diagnosticos\problemas\</c>
/// (ADR 0044): one folder per mark with <c>log.txt</c> and <c>screen.png</c>, and one
/// <c>problemas.log</c> with a line per mark. Old folders beyond <see cref="MaxFolders"/> are
/// dropped so it can never grow without limit. Never throws.
/// </summary>
public sealed class FileProblemStore(string folder, string appLogPath, Func<byte[]?> capture) : IProblemStore
{
    public const int MaxFolders = 20;
    public const int MaxLogLines = 400;

    public static string DefaultFolder { get; } = Path.Combine(DiagnosticPackageFiles.DefaultFolder, "problemas");

    public IReadOnlyList<string>? ReadAppLogLines() => DiagnosticFiles.ReadLastLines(appLogPath, 4000);

    public bool SaveLog(string folderName, string text)
    {
        try
        {
            string directory = Path.Combine(folder, folderName);
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "log.txt"), text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            Trim();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public bool SaveScreenshot(string folderName)
    {
        try
        {
            byte[]? png = capture();
            if (png is null)
            {
                return false;
            }

            File.WriteAllBytes(Path.Combine(folder, folderName, "screen.png"), png);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public void AppendLine(string line)
    {
        try
        {
            Directory.CreateDirectory(folder);
            File.AppendAllText(Path.Combine(folder, "problemas.log"), line + Environment.NewLine, Encoding.UTF8);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The folder already has the evidence; the index line is a convenience.
        }
    }

    private void Trim()
    {
        try
        {
            var old = new DirectoryInfo(folder).GetDirectories("problema-*")
                .OrderByDescending(directory => directory.Name, StringComparer.Ordinal)
                .Skip(MaxFolders);
            foreach (DirectoryInfo directory in old)
            {
                directory.Delete(recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Trimming is housekeeping: try again at the next mark.
        }
    }
}

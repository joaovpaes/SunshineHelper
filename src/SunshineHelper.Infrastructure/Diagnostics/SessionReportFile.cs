using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.Infrastructure.Diagnostics;

/// <summary>Writes <c>relatorio-sessao.md</c> next to <c>app.log</c> (ROADMAP T1).</summary>
public static class SessionReportFile
{
    /// <summary>Sums the last session of the log and writes the report; false when there is no session
    /// or the file cannot be written. Never throws: a report must not disturb the end of a session.</summary>
    public static bool TryWrite(string logPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logPath);

        try
        {
            var entries = AppLogSource.ReadEntries(logPath);
            if (LastSessionWindow.Find(entries) is not { } span)
            {
                return false;
            }

            string text = SessionReport.ToMarkdown(SessionReport.Summarize(entries, span), span);
            string folder = Path.GetDirectoryName(Path.GetFullPath(logPath))!;
            File.WriteAllText(Path.Combine(folder, SessionReport.FileName), text);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}

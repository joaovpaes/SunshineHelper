using System.Globalization;
using System.Text;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Domain.Diagnostics;

namespace SunshineHelper.Application.Diagnostics;

/// <summary>Where the person pressed "Mark problem".</summary>
public enum ProblemOrigin
{
    Tray,
    Overlay,
}

/// <summary>What one mark kept. <see cref="Saved"/> is false when nothing could be written.</summary>
public sealed record ProblemMark(bool Saved, string FolderName, string Game, int LogLines, bool Screenshot);

/// <summary>The files a mark writes, in <c>diagnosticos\problemas</c> (ADR 0044). Never throws.</summary>
public interface IProblemStore
{
    /// <summary>Lines of <c>app.log</c>, oldest first; null when it cannot be read.</summary>
    IReadOnlyList<string>? ReadAppLogLines();

    /// <summary>Writes <c>log.txt</c> into the mark's folder (created on demand).</summary>
    bool SaveLog(string folderName, string text);

    /// <summary>Saves <c>screen.png</c> of the main monitor into the mark's folder.</summary>
    bool SaveScreenshot(string folderName);

    /// <summary>Adds one line to <c>problemas.log</c>.</summary>
    void AppendLine(string line);
}

/// <summary>
/// "Mark problem" (T3, ADR 0037): keeps the last two minutes of the app's log, a picture of the main
/// monitor and the current game, and adds a line to <c>problemas.log</c>, so the evidence of what
/// just went wrong is there when the person tests on the phone and looks at it later. Local only:
/// nothing is sent anywhere, and the log is redacted again before it is kept (P11).
/// </summary>
public sealed class ProblemMarker(IProblemStore store, IPlayniteGameSource game, TimeProvider time, IDiagnosticLog log)
{
    public static readonly TimeSpan LogWindow = TimeSpan.FromMinutes(2);

    public const int MaxLogLines = 400;

    public ProblemMark Mark(ProblemOrigin origin)
    {
        DateTime now = time.GetLocalNow().DateTime;
        string folder = string.Create(CultureInfo.InvariantCulture, $"problema-{now:yyyyMMdd-HHmmss}");
        string gameName = PlayniteGameRecord.TryParse(game.Read())?.Name ?? "-";

        List<string> kept = [];
        foreach (string line in store.ReadAppLogLines() ?? [])
        {
            DiagnosticEntry? entry = DiagnosticLogParsers.ParseAppLine(line);
            if (entry is not null && entry.Time <= now && now - entry.Time <= LogWindow)
            {
                kept.Add(LogRedactor.Redact(line));
            }
        }

        if (kept.Count > MaxLogLines)
        {
            kept = kept.GetRange(kept.Count - MaxLogLines, MaxLogLines);
        }

        StringBuilder text = new();
        foreach (string line in kept)
        {
            text.AppendLine(line);
        }

        if (!store.SaveLog(folder, text.ToString()))
        {
            log.Write(DiagnosticLevel.Warning, "problem", DiagnosticEvents.ProblemMarkNotSaved, "mark not saved: the folder could not be written");
            return new ProblemMark(false, folder, gameName, kept.Count, false);
        }

        bool screen = store.SaveScreenshot(folder);
        string origemText = origin == ProblemOrigin.Overlay ? "overlay" : "tray";
        store.AppendLine(string.Create(
            CultureInfo.InvariantCulture,
            $"{now:yyyy-MM-dd HH:mm:ss} | {origemText} | game: {gameName} | log {kept.Count} lines | screen {(screen ? "yes" : "no")} | {folder}"));
        log.Write(DiagnosticLevel.Info, "problem", DiagnosticEvents.ProblemMarked, string.Create(CultureInfo.InvariantCulture, $"marked from {origemText}: {folder}, log {kept.Count} lines, screen {(screen ? "yes" : "no")}"));
        return new ProblemMark(true, folder, gameName, kept.Count, screen);
    }
}

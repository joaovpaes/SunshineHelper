using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.Infrastructure.Diagnostics;

/// <summary>What is pending on the PC: the session snapshot and the frozen game.</summary>
public sealed class StateSource(string sessionPath, string pausedPath) : IDiagnosticSource
{
    public string Name => "state";

    public Task<DiagnosticSourceResult> CollectAsync(DiagnosticWindow window, CancellationToken cancellationToken)
    {
        List<string> warnings = [];
        return Task.FromResult(new DiagnosticSourceResult(Name)
        {
            HasLog = false,
            State =
            [
                .. Read(sessionPath, DiagnosticState.SnapshotLines, warnings),
                .. Read(pausedPath, DiagnosticState.PausedLines, warnings),
            ],
            Warnings = warnings,
        });
    }

    // A file that is there but cannot be read must not pass as "nothing pending".
    private static IReadOnlyList<string> Read(string path, Func<string?, IReadOnlyList<string>> lines, List<string> warnings)
    {
        bool exists = File.Exists(path);
        string? text = exists ? DiagnosticFiles.ReadText(path) : null;
        if (exists && text is null)
        {
            warnings.Add(Path.GetFileName(path) + " exists but could not be read");
            return [];
        }

        return lines(text);
    }
}

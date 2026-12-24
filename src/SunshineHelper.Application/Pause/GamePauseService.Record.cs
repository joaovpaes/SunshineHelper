using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.Application.Pause;

/// <summary>The record on disk (<c>paused.json</c>): written before freezing, deleted after the game runs again.</summary>
public sealed partial class GamePauseService
{
    private async Task<bool> TryWriteAsync(PausedGame record, CancellationToken cancellationToken)
    {
        try
        {
            await _store.WriteAtomicAsync(PausedGameSerializer.Serialize(record), cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.PausedFileProblem, "paused.json could not be written (" + ex.Message + ")");
            return false;
        }
    }

    /// <summary>The record on disk; a broken one is deleted (there is nothing safe to unfreeze).</summary>
    private async Task<PausedGame?> ReadAsync(CancellationToken cancellationToken)
    {
        string? json;
        try
        {
            json = await _store.ReadAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.PausedFileProblem, "paused.json could not be read (" + ex.Message + ")");
            return null;
        }

        if (json is null)
        {
            return null;
        }

        PausedGame? paused = PausedGameSerializer.TryDeserialize(json);
        if (paused is null)
        {
            _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.PausedFileProblem, "paused.json was not valid and was deleted");
            await ForgetAsync(cancellationToken).ConfigureAwait(false);
        }

        return paused;
    }

    private async Task ForgetAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _store.DeleteAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.PausedFileProblem, "paused.json could not be deleted (" + ex.Message + ")");
        }
    }
}

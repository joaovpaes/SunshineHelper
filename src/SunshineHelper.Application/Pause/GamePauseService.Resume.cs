using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.Application.Pause;

/// <summary>Letting the frozen game run again: asked for, after too long, or when its window comes to the front.</summary>
public sealed partial class GamePauseService
{
    /// <summary>
    /// Unfreezes the game when its window is in front again (docs/adr/0021-tela-janelas-do-overlay.md,
    /// addendum): after A on the Windows screen brought another window to the front, the game
    /// stays frozen until the person goes back to it, by any means.
    /// </summary>
    /// <param name="foregroundProcessId">The process of the window in front now (0 when none).</param>
    public async Task<ResumeResult> ResumeIfInFrontAsync(int foregroundProcessId, CancellationToken cancellationToken)
    {
        if (foregroundProcessId <= 0 || _paused is not { } paused || paused.Id != foregroundProcessId)
        {
            return ResumeResult.NothingPaused;
        }

        return await ResumeAsync("the game is in front again", cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Unfreezes the game named in <c>paused.json</c>, if any. Safe to call at any time.</summary>
    /// <param name="why">Goes to the log ("overlay closed", "the app is closing"...).</param>
    public async Task<ResumeResult> ResumeAsync(string why, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await ResumeCoreAsync(why, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Unfreezes the game when it has been frozen for <see cref="MaxPause"/> or longer.</summary>
    public async Task<ResumeResult> ResumeIfExpiredAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            PausedGame? paused = await ReadAsync(cancellationToken).ConfigureAwait(false);
            if (paused is null || _time.GetUtcNow() - paused.PausedAt < MaxPause)
            {
                return ResumeResult.NothingPaused;
            }

            return await ResumeCoreAsync("it was paused for 10 minutes", cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// "Back to Playnite" in the overlay (E19c, addendum of docs/adr/0021-tela-janelas-do-overlay.md):
    /// lets the launcher frozen with the game (Q3b) run again, so it can come to the front, and keeps
    /// the game frozen. The record loses the launcher only after it runs again; a launcher that does
    /// not unfreeze stays in it, so the next resume tries again (unfreezing a running process changes
    /// nothing).
    /// </summary>
    public async Task<ResumeResult> ResumeLauncherAsync(string why, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            PausedGame? paused = await ReadAsync(cancellationToken).ConfigureAwait(false);
            if (paused?.Launcher is not { } launcher)
            {
                return ResumeResult.NothingPaused;
            }

            ProcessPauseResult result = _pauser.Unfreeze(launcher.ToIdentity());
            if (result is not (ProcessPauseResult.Done or ProcessPauseResult.Gone))
            {
                _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.ResumeFailed, "could not resume the launcher '" + launcher.Name + "' (" + why + "); the game stays paused");
                return ResumeResult.Failed;
            }

            await TryWriteAsync(paused with { Launcher = null }, cancellationToken).ConfigureAwait(false);
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.Resumed, "resumed the launcher '" + launcher.Name + "' (" + why + "); the game stays paused");
            return result == ProcessPauseResult.Done ? ResumeResult.Resumed : ResumeResult.Gone;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<ResumeResult> ResumeCoreAsync(string why, CancellationToken cancellationToken)
    {
        PausedGame? paused = await ReadAsync(cancellationToken).ConfigureAwait(false);
        if (paused is null)
        {
            return ResumeResult.NothingPaused;
        }

        ProcessPauseResult result = paused.Elevated
            ? (await RunTaskAsync(ElevatedCloseOperation.Resume, paused.ToIdentity(), cancellationToken).ConfigureAwait(false)).Result
            : _pauser.Unfreeze(paused.ToIdentity());

        // The launcher frozen with the game (Q3b) always runs again too; both are tried even when
        // the first one fails, and the record stays until neither is left frozen.
        ProcessPauseResult launcherResult = paused.Launcher is { } launcher
            ? _pauser.Unfreeze(launcher.ToIdentity())
            : ProcessPauseResult.Done;
        bool launcherBack = launcherResult is ProcessPauseResult.Done or ProcessPauseResult.Gone;
        if (paused.Launcher is { } resumedLauncher && launcherBack)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.Resumed, "resumed the launcher '" + resumedLauncher.Name + "' (" + why + ")");
        }

        switch (result)
        {
            case ProcessPauseResult.Done when launcherBack:
                _paused = null;
                await ForgetAsync(cancellationToken).ConfigureAwait(false);
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.Resumed, "resumed '" + paused.Name + "' (" + why + ")");
                return ResumeResult.Resumed;
            case ProcessPauseResult.Gone when launcherBack:
                _paused = null;
                await ForgetAsync(cancellationToken).ConfigureAwait(false);
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.Resumed, "'" + paused.Name + "' is gone; nothing to resume (" + why + ")");
                return ResumeResult.Gone;
            default:
                _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.ResumeFailed, "could not resume '" + paused.Name + "'" + (launcherBack ? string.Empty : " or its launcher") + " (" + why + "); the app tries again when the overlay opens and when the app starts");
                return ResumeResult.Failed;
        }
    }
}

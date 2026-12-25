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

    /// <summary>
    /// Runs <paramref name="work"/> with the frozen game running, and freezes it again: a frozen window does not obey, not even
    /// to be minimized (docs/adr/0070-modo-desktop-para-corrigir-erros.md). The record stays all along, so an app that dies in
    /// between leaves nothing frozen for good, and the 10 minutes go on counting. With nothing frozen it only runs the work.
    /// </summary>
    /// <returns>False when the frozen game runs as administrator: the app cannot reach its window, so it stays frozen and nothing
    /// is done.</returns>
    public async Task<bool> RunBrieflyAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(work);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_paused is not { } game || await ReadAsync(cancellationToken).ConfigureAwait(false) is not { } record)
            {
                await work(cancellationToken).ConfigureAwait(false);
                return true;
            }

            if (record.Elevated)
            {
                return false;
            }

            _ = _pauser.Unfreeze(game);
            try
            {
                await work(cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                ProcessPauseResult again = _pauser.Freeze(game);
                if (again != ProcessPauseResult.Done)
                {
                    _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.PauseSkipped, "'" + game.Name + "' ran for a moment and was not paused again (" + again + ")");
                    _ = await ResumeCoreAsync("it could not be paused again", CancellationToken.None).ConfigureAwait(false);
                }
            }

            return true;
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

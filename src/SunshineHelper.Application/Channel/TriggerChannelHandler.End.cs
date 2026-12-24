using System.Globalization;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Session;
using SunshineHelper.Protocol;

namespace SunshineHelper.Application.Channel;

/// <summary>"The stream ended", told by Sunshine or found out by the app: the game to close is chosen and the PC goes back to how it
/// was.</summary>
public sealed partial class TriggerChannelHandler
{
    /// <summary>
    /// Ends the session only if the snapshot on disk still belongs to
    /// <paramref name="sessionId"/> when this call gets its turn. In-process only, for the
    /// Sunshine watchdog (docs/adr/0013-sunshine-encerrado-restaura.md): between deciding
    /// that a session is dead and getting through the gate, a new session-start may already
    /// have restored it and applied a new one, which must not be reverted by mistake.
    /// </summary>
    /// <returns>With no <see cref="ChannelResponse.State"/> when the snapshot could not be read at that instant:
    /// nothing was decided and nothing was touched, so the caller may ask again.</returns>
    public async Task<ChannelResponse> EndSessionIfCurrentAsync(
        string sessionId,
        string reason,
        CancellationToken serverLifetime)
    {
        var request = new TriggerRequest { Op = TriggerOp.SessionEnd, Reason = reason };
        var response = await RaceAsync(
            request,
            (endRequest, cancellationToken) => EndIfCurrentAsync(sessionId, endRequest, cancellationToken),
            serverLifetime).ConfigureAwait(false);

        _log.Write(
            response.Ok ? DiagnosticLevel.Info : DiagnosticLevel.Error,
            "channel",
            DiagnosticEvents.InProcessEndAnswered,
            string.Create(
                CultureInfo.InvariantCulture,
                $"in-process end answered: reason '{reason}', ok {response.Ok}, state '{response.State}'{(response.Error is { } error ? ", error: " + error : string.Empty)}"));

        return response;
    }

    private async Task<ChannelResponse> EndIfCurrentAsync(string sessionId, TriggerRequest request, CancellationToken cancellationToken)
    {
        string? current = await _orchestrator.ReadSessionIdAsync(cancellationToken).ConfigureAwait(false);
        if (current is null && _orchestrator.HasSessionOnDisk)
        {
            // Another program had the file open: that says nothing about whose session it is.
            return new ChannelResponse { Ok = false, Error = "Não foi possível ler o snapshot da sessão; nada foi restaurado." };
        }

        if (!string.Equals(current, sessionId, StringComparison.Ordinal))
        {
            return new ChannelResponse { Ok = true, State = ChannelState.NothingToDo };
        }

        SessionRestoreResult result = await EndAsync(request, cancellationToken).ConfigureAwait(false);
        return result.NotRead ? ToResponse(result) with { State = null } : ToResponse(result);
    }

    private async Task<SessionRestoreResult> EndAsync(TriggerRequest request, CancellationToken cancellationToken)
    {
        // A plain disconnect leaves the launcher open: the client may still /resume, and
        // Sunshine ends the stream on its own if the app it launched is gone.
        bool disconnect = string.Equals(request.Reason, SessionEndReason.Disconnect, StringComparison.Ordinal);
        _ = TakeStartNotices();
        HashSet<string> modulesToLeave = disconnect
            ? new HashSet<string>(StringComparer.Ordinal) { LauncherModule.ModuleId, SilentLaunchersModule.ModuleId }
            : new HashSet<string>(StringComparer.Ordinal);

        // Only a plain disconnect can be resumed.
        StreamOrigin? origin = disconnect
            ? await _orchestrator.ReadStreamOriginAsync(cancellationToken).ConfigureAwait(false)
            : null;

        // "Quit" in Moonlight: the game is chosen before the launcher module closes Playnite, and
        // asked to close only after everything is back (addendum 9 of ADR 0016).
        GameCandidate? quitGame = await ChooseQuitGameAsync(request.Reason, cancellationToken).ConfigureAwait(false);
        var result = await _orchestrator.RestoreAsync(modulesToLeave, cancellationToken).ConfigureAwait(false);
        _disconnected = result.Status is RestoreStatus.Restored or RestoreStatus.Incomplete ? origin : null;
        if (quitGame is not null && _quitCloser is not null)
        {
            _quitCloser.StartClosing(quitGame, cancellationToken);
        }

        // "Quit" after a disconnect has nothing left to revert, but the stream only ends for good here
        // (E24; addendum 10 of ADR 0062 for desktop Playnite).
        if (!disconnect)
        {
            _playniteDesktop?.ReopenIfMarked();
        }

        if (!disconnect && _silentLaunchers is not null)
        {
            await _silentLaunchers.ScheduleCloseAsync(cancellationToken).ConfigureAwait(false);
        }

        return result;
    }

    /// <summary>The game to ask to close, only for the real end of the stream ("Quit"): never for a
    /// plain disconnect (it may still be resumed) nor when Sunshine itself went away.</summary>
    private async Task<GameCandidate?> ChooseQuitGameAsync(string? reason, CancellationToken cancellationToken)
    {
        if (_quitCloser is null
            || string.Equals(reason, SessionEndReason.Disconnect, StringComparison.Ordinal)
            || string.Equals(reason, SessionEndReason.SunshineExited, StringComparison.Ordinal))
        {
            return null;
        }

        StreamOrigin? stream = await _orchestrator.ReadStreamOriginAsync(cancellationToken).ConfigureAwait(false);
        if (stream is not null)
        {
            return _quitCloser.Choose(stream.StartedAt);
        }

        // "Back" on the tablet already ended the session as a plain disconnect, so "Quit" arrives
        // with no session on disk: the stream that disconnect kept for a /resume is the one to use (F-11).
        if (_disconnected is { } kept)
        {
            _log.Write(DiagnosticLevel.Info, "closeGame", DiagnosticEvents.QuitAfterDisconnect, "quit: session already ended by a disconnect; using the stream it kept");
            return _quitCloser.Choose(kept.StartedAt);
        }

        _log.Write(DiagnosticLevel.Info, "closeGame", DiagnosticEvents.QuitNoSession, "quit: no session on disk and no disconnected stream; nothing to close");
        return null;
    }
}

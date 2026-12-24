using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.CloseGame;

/// <summary>
/// "Close the game" chosen on the overlay's home screen (E19c-2, addendum 10 of
/// docs/adr/0016-fechar-jogo-pelo-controle.md).
/// </summary>
public sealed partial class CloseGameService
{
    /// <summary>
    /// One round for the game Playnite points at, not for the window in front: the person confirmed
    /// the question on the overlay, so the combo being off on the General screen does not matter, and
    /// the pause after a round does not apply (nothing in front can be hit by mistake). Everything
    /// else is the combo's: the same protections (<see cref="CloseGameProtection"/>, including "started
    /// during the stream"), a polite request first, the scheduled task for a game that runs as
    /// administrator, and one process at a time.
    /// </summary>
    /// <remarks>A game that did not close is remembered like in the combo (<see cref="PendingConfirmation"/>):
    /// choosing again within <see cref="ConfirmWindow"/> ends <em>that same process</em>; it is never
    /// looked for again.</remarks>
    public async Task<CloseGameOutcome> HandleOverlayAsync(PauseTargetResolver resolver, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(resolver);

        if (Interlocked.CompareExchange(ref _busy, 1, 0) != 0)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CloseIgnored, "overlay: still waiting for the previous game to close");
            return new CloseGameOutcome(CloseGameResult.Busy);
        }

        try
        {
            return await RunOverlayAsync(resolver, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            Volatile.Write(ref _busy, 0);
        }
    }

    private async Task<CloseGameOutcome> RunOverlayAsync(PauseTargetResolver resolver, CancellationToken cancellationToken)
    {
        AppSettings settings = _settings.Current;
        CloseConfirmation.Taken taken = _confirmation.Take(heedCooldown: false);
        LogExpired(taken);
        if (taken.Confirmed is { } pending)
        {
            return await AnnounceAsync(pending, () => ForceAsync(pending, settings, cancellationToken)).ConfigureAwait(false);
        }

        SessionStatus status = await _session.ReadAsync(cancellationToken).ConfigureAwait(false);
        if (status.Kind != SessionStatusKind.Active || status.Since is not { } sessionStartedAt)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CloseIgnored, "overlay: no stream is on");
            return new CloseGameOutcome(CloseGameResult.NoSession);
        }

        PauseTargetResult? found = resolver.Resolve(settings);
        if (found is null)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CloseIgnored, "overlay: Playnite reports no game with a window; nothing was closed");
            return new CloseGameOutcome(CloseGameResult.NoTarget);
        }

        if (found.Game is not { } game)
        {
            bool ambiguous = found.Refused?.Result == PauseResult.AmbiguousTarget;
            _log.Write(
                DiagnosticLevel.Info,
                Area,
                DiagnosticEvents.CloseProtected,
                ambiguous
                    ? "overlay: more than one program could be the game, and the app does not guess; nothing was closed"
                    : "overlay: the game is protected (" + (found.Refused?.Detail ?? "protected") + "); nothing was closed");
            return new CloseGameOutcome(ambiguous ? CloseGameResult.AmbiguousTarget : CloseGameResult.Protected);
        }

        CloseGameProtectionReason reason = CloseGameProtection.Check(game.Process, sessionStartedAt, settings);
        if (reason != CloseGameProtectionReason.None)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CloseProtected, "overlay: '" + game.Process.Name + "' is protected (" + Describe(reason) + "); nothing was closed");
            return new CloseGameOutcome(CloseGameResult.Protected, game.Process.Name, reason);
        }

        if (!game.Elevated && game.Window == 0)
        {
            if (_leaving is { On: true })
            {
                // Nothing to ask it: it is either on its way out or stuck, and the wait tells which.
                var windowless = new Target(game.Process, Elevated: false);
                return await AnnounceAsync(
                    windowless,
                    () => WaitAfterRequestAsync(windowless, settings, "overlay: '" + game.Process.Name + "' has no window to ask", cancellationToken)).ConfigureAwait(false);
            }

            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CloseIgnored, "overlay: '" + game.Process.Name + "' has no window to ask; nothing was closed");
            return new CloseGameOutcome(CloseGameResult.NoTarget, game.Process.Name);
        }

        _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CloseAsked, "overlay: will ask '" + game.Process.Name + "' to close (source " + found.Source + ")");
        var target = new Target(game.Process, game.Elevated);
        return await AnnounceAsync(target, () => CloseTargetAsync(target, game.Window, settings, cancellationToken)).ConfigureAwait(false);
    }
}

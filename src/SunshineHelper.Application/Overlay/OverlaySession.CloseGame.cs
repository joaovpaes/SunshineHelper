using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Domain.Features;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// "Close the game" on the home screen (E19c-2, addendum 10 of
/// docs/adr/0016-fechar-jogo-pelo-controle.md), behind the switch <c>overlay.closeGame</c>. After
/// the question, A lets the frozen game run (a frozen program does not answer a request to close),
/// closes the overlay and asks the game Playnite points at to close, as clicking its X does. How it
/// went is said by the alert of the close-game combo (screen 33), because the overlay is gone. Choosing
/// it again while the game is still there ends that same process.
/// </summary>
public sealed partial class OverlaySession
{
    private bool CloseGameOn => new FeatureFlags(_host.Settings).IsEnabled(FeatureCatalog.CloseGameFromOverlayKey);

    /// <summary>The launcher is back in front after the close: Playnite must not stay "not active" (D-PLAYNITE-PRESO-EM-EXECUCAO).
    /// Off the UI thread: finding its window reads the process list.</summary>
    private void LauncherReturned()
    {
        var quiet = _host.PlayniteQuiet;
        if (quiet is not null)
        {
            Task.Run(quiet.LauncherReturned).Observe(_fireLog, "overlay", "launcher returned");
        }
    }

    private async Task CloseGameAsync()
    {
        CloseGameService? closeGame = _host.CloseGame;
        var targets = _host.GameTargets;
        if (closeGame is null || targets is null)
        {
            _note = Text("Overlay.CloseGame.Unavailable");
            _noteKind = OverlayNoteKind.Warn;
            _host.Log(DiagnosticLevel.Warning, "overlay", "close the game: the close-game service is not available; nothing was closed");
            Render();
            return;
        }

        _busy = true;

        // The A that confirmed is still down, and the game reads the controller too.
        await _input.WaitForReleaseAsync();
        await _freeze.ReleaseAsync("the game is closed from the overlay");

        if (_window is null)
        {
            // Closed meanwhile (the stream ended).
            _busy = false;
            return;
        }

        _previousForeground = 0;
        _busy = false;
        await CloseAsync();

        var alert = _host.CloseGameAlert;
        alert?.RoundStartedFromOverlay(null);
        try
        {
            CloseGameOutcome outcome = await closeGame.HandleOverlayAsync(targets, CancellationToken.None);
            _host.Log(DiagnosticLevel.Info, "overlay", "close the game: " + outcome.Result);
            alert?.Completed(outcome with { ProcessName = outcome.ProcessName is null ? null : _host.GameNames.Display(outcome.ProcessName) });
            if (outcome.Result is CloseGameResult.Closed or CloseGameResult.Forced)
            {
                LauncherReturned();
            }

            if (outcome.Result == CloseGameResult.AwaitingConfirmation
                && await closeGame.WatchLateExitAsync(CancellationToken.None) is { } late)
            {
                alert?.ClosedLate(_host.GameNames.Display(late));
                LauncherReturned();
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _host.Log(DiagnosticLevel.Warning, "overlay", "close the game failed: " + ex.Message);
            alert?.Reset();
        }
    }
}

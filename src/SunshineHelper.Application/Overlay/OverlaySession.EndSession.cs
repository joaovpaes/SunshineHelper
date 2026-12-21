using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Domain.Features;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// "End session" on the home screen (I43a, docs/adr/0068-encerrar-sessao-pelo-overlay.md), behind the switch
/// <c>overlay.endSession</c>. After the question, A lets the frozen game and Playnite run, closes the overlay and
/// starts <see cref="EndSessionService"/>; when it stops halfway, the alert of the close-game combo says why.
/// </summary>
public sealed partial class OverlaySession
{
    private bool _endSessionRead;

    private bool EndSessionOn => new FeatureFlags(_host.Settings).IsEnabled(FeatureCatalog.EndSessionKey);

    /// <summary>Once per opening: the gate lasts as long as the stream.</summary>
    private async Task RefreshEndSessionAsync()
    {
        if (EndSessionOn && !_endSessionRead)
        {
            _endSessionRead = true;
            _model.ShowEndSession(await _host.CanEndSessionAsync());
        }
    }

    private async Task EndSessionAsync()
    {
        _busy = true;

        // The A that confirmed is still down, and the game reads the controller too.
        await _input.WaitForReleaseAsync();
        await _freeze.ReleaseAsync("the session is ended from the overlay");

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
        alert?.EndSessionStarted(_host.CurtainCoversEndSession);
        try
        {
            EndSessionOutcome outcome = await _host.EndSessionAsync(CancellationToken.None);
            _host.Log(DiagnosticLevel.Info, "overlay", "end session: " + outcome.Result);
            alert?.EndSessionCompleted(outcome with { ProcessName = outcome.ProcessName is null ? null : _host.GameNames.Display(outcome.ProcessName) });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _host.Log(DiagnosticLevel.Warning, "overlay", "end session failed: " + ex.GetType().Name);
            alert?.EndSessionCompleted(new EndSessionOutcome(EndSessionResult.PlayniteStillOpen));
        }
    }
}

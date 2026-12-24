using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// "End session" on the home screen (I43a, docs/adr/0068-encerrar-sessao-pelo-overlay.md). After the question, A lets the frozen game and Playnite run, closes the overlay and
/// starts <see cref="EndSessionService"/>; when it stops halfway, the alert of the close-game combo says why.
/// </summary>
public sealed partial class OverlaySession
{
    private bool _endSessionRead;

    /// <summary>Once per opening: the gate lasts as long as the stream.</summary>
    private async Task RefreshEndSessionAsync()
    {
        if (!_endSessionRead)
        {
            _endSessionRead = true;
            _screen.Model.ShowEndSession(await _host.CanEndSessionAsync());
        }
    }

    private async Task EndSessionAsync()
    {
        _screen.Busy = true;

        // The A that confirmed is still down, and the game reads the controller too.
        await _input.WaitForReleaseAsync();
        await _freeze.ReleaseAsync("the session is ended from the overlay");

        if (_screen.Window is null)
        {
            // Closed meanwhile (the stream ended).
            _screen.Busy = false;
            return;
        }

        _previousForeground = 0;
        _screen.Busy = false;
        await CloseAsync();

        // A curtain covers it from start to end (I43b): the alert does not say it too.
        var alert = _host.CloseGameAlert;
        alert?.EndSessionStarted(covered: _host.Live.Current.Stream is { Curtain: true });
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

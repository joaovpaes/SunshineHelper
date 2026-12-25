using SunshineHelper.Application.DesktopMode;
using SunshineHelper.Application.Features;
using SunshineHelper.Domain.Features;

namespace SunshineHelper.Application.Overlay;

/// <summary>"Desktop mode" on the Problem tab (CE5, docs/adr/0070-modo-desktop-para-corrigir-erros.md). The overlay stays in front
/// while the game and Playnite get out of the way, so what goes wrong can still be said; then it closes over Windows, and the game
/// stays frozen as when another window is brought to the front. Everything here runs on the overlay's thread.</summary>
internal sealed class OverlayDesktopMode
{
    private readonly IOverlayServices _host;
    private readonly OverlayPresenter _screen;
    private readonly OverlayInputGate _input;
    private readonly OverlayFreeze _freeze;
    private readonly OverlayFocus _focus;
    private readonly Func<Task> _close;

    /// <param name="host">The app's services.</param>
    /// <param name="screen">What the overlay shows.</param>
    /// <param name="input">The controller: the A that confirmed has to be up before the game runs for a moment.</param>
    /// <param name="freeze">The pause of the game.</param>
    /// <param name="focus">Told that nobody gets the focus back.</param>
    /// <param name="close">Closes the overlay; ends when it is closed.</param>
    public OverlayDesktopMode(IOverlayServices host, OverlayPresenter screen, OverlayInputGate input, OverlayFreeze freeze, OverlayFocus focus, Func<Task> close)
    {
        _host = host;
        _screen = screen;
        _input = input;
        _freeze = freeze;
        _focus = focus;
        _close = close;
    }

    /// <summary>With the switch on, and not already in the mode: the way out is "Back to Playnite".</summary>
    public bool Offered => new FeatureFlags(_host.Settings).IsEnabled(FeatureCatalog.DesktopModeKey) && !_host.Live.Current.Desktop;

    public async Task OpenAsync()
    {
        _screen.Busy = true;
        await _input.WaitForReleaseAsync();

        if (_screen.Window is not { } window)
        {
            // Closed meanwhile (the stream ended).
            _screen.Busy = false;
            return;
        }

        DesktopModeResult result = await _host.OpenDesktopModeAsync(CancellationToken.None);
        if (!ReferenceEquals(_screen.Window, window))
        {
            // Closed before it answered: an overlay opened since is not this one's.
            return;
        }

        _screen.Busy = false;
        if (result != DesktopModeResult.Opened)
        {
            _screen.Say(OverlayNoteKind.Warn, result == DesktopModeResult.GameStays ? "Overlay.DesktopMode.GameStays" : "Overlay.DesktopMode.Failed");
            _screen.Render();
            return;
        }

        if (_host.Pause.IsPaused)
        {
            _freeze.Hold("the Windows desktop");
        }

        _focus.ForgetPrevious();
        await _close();
    }
}

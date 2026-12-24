using System.Globalization;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// The first showing of the window, paid when a stream starts instead of over the game
/// (D-OVERLAY-PRIMEIRA-ABERTURA). It moved out of <see cref="OverlaySession"/> without changing what it does (REF2c).
/// </summary>
internal sealed class OverlayWarmUp
{
    /// <summary>Long enough for Windows to draw the window once.</summary>
    private static readonly TimeSpan _warmUpStay = TimeSpan.FromMilliseconds(100);

    private readonly IOverlayServices _host;
    private readonly IOverlayDesktop _desktop;
    private readonly IOverlayClock _clock;
    private readonly OverlayPresenter _screen;

    /// <summary>The window was already shown once since the app started: nothing left to pay.</summary>
    private bool _windowWarm;

    public OverlayWarmUp(IOverlayServices host, IOverlayDesktop desktop, IOverlayClock clock, OverlayPresenter screen)
    {
        _host = host;
        _desktop = desktop;
        _clock = clock;
        _screen = screen;
    }

    /// <summary>An opening made the window: nothing left to pay.</summary>
    public void WindowMade() => _windowWarm = true;

    /// <summary>Shows a window of its own outside the screen and closes it. It never takes the focus, reads the
    /// controller or touches the game, and an opening meanwhile goes on as always.</summary>
    public async Task RunAsync()
    {
        if (_windowWarm)
        {
            return;
        }

        _windowWarm = true;
        TimeSpan started = _clock.Elapsed;
        IOverlaySurface window = _desktop.CreateSurface(_host.GameNames.Display, cover: null);
        try
        {
            window.OpenOffScreen();
            window.Render(new OverlayModel(), new OverlayView(_screen.Text("Overlay.Status.Streaming"), false, null, OverlayNoteKind.None, false, true, true, null, null));
            int ms = (int)(_clock.Elapsed - started).TotalMilliseconds;
            _host.Log(
                DiagnosticLevel.Info,
                "overlay",
                DiagnosticEvents.OverlayWindowWarmUp,
                string.Create(CultureInfo.InvariantCulture, $"window shown once outside the screen in {ms} ms"));
            await _clock.Delay(_warmUpStay);
        }
        finally
        {
            window.Close();
        }
    }
}

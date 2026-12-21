using System.Globalization;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Domain.Features;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// The first showing of the window, paid when a stream starts instead of over the game
/// (D-OVERLAY-PRIMEIRA-ABERTURA), behind the switch <c>overlay.warmUpWindow</c>.
/// </summary>
public sealed partial class OverlaySession
{
    /// <summary>Long enough for Windows to draw the window once.</summary>
    private static readonly TimeSpan _warmUpStay = TimeSpan.FromMilliseconds(100);

    /// <summary>The window was already shown once since the app started: nothing left to pay.</summary>
    private bool _windowWarm;

    /// <summary>Shows a window of its own outside the screen and closes it. It never takes the focus, reads the
    /// controller or touches the game, and an opening meanwhile goes on as always.</summary>
    public async Task WarmUpAsync()
    {
        if (_windowWarm || IsOpen || !new FeatureFlags(_host.Settings).IsEnabled(FeatureCatalog.WarmUpWindowKey))
        {
            return;
        }

        _windowWarm = true;
        TimeSpan started = _clock.Elapsed;
        IOverlaySurface window = _desktop.CreateSurface(_host.GameNames.Display, cover: null);
        try
        {
            window.OpenOffScreen();
            window.Render(new OverlayModel(), new OverlayView(Text("Overlay.Status.Streaming"), false, null, OverlayNoteKind.None, false, true, true, null, null));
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

using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// The RTSS statistics row of the home screen (I32), behind the switch <c>overlay.rtssOsd</c>: A shows or hides RTSS's
/// statistics over the game. Only while a stream session is on, because the session's snapshot
/// (<see cref="RtssOsdModule"/>) is what puts them back as they were at the end (P2).
/// </summary>
public sealed partial class OverlaySession
{
    private TimeSpan _nextOsdRead;

    private bool RtssOsdOn => new FeatureFlags(_host.Settings).IsEnabled(FeatureCatalog.RtssOsdToggleKey);

    private async Task RefreshRtssOsdAsync(SessionStatus status)
    {
        if (!RtssOsdOn || status.Kind != SessionStatusKind.Active)
        {
            _model.ShowRtssOsd(null);
            _nextOsdRead = TimeSpan.Zero;
            return;
        }

        // Like the RTSS warning: it lists the running programs, so never more often than every 2 s (P13).
        if (_clock.Elapsed >= _nextOsdRead)
        {
            _nextOsdRead = _clock.Elapsed + _rtssInterval;
            _model.ShowRtssOsd(await _host.ReadRtssOsdAsync());
        }
    }

    private async Task ToggleRtssOsdAsync()
    {
        if (_model.RtssOsd is not { } before)
        {
            return;
        }

        _busy = true;
        Render();

        bool? after = await _host.SetRtssOsdAsync(!before);
        bool changed = after == !before;
        _busy = false;
        _model.ShowRtssOsd(after);
        _nextOsdRead = _clock.Elapsed + _rtssInterval;
        _note = Text(!changed ? "Overlay.RtssOsd.Failed" : after == true ? "Overlay.RtssOsd.TurnedOn" : "Overlay.RtssOsd.TurnedOff");
        _noteKind = changed ? OverlayNoteKind.Ok : OverlayNoteKind.Warn;
        _host.Log(
            changed ? DiagnosticLevel.Info : DiagnosticLevel.Warning,
            "overlay",
            changed ? DiagnosticEvents.RtssOsdChanged : DiagnosticEvents.RtssOsdRefused,
            changed ? "rtss-osd: statistics " + (after == true ? "on" : "off") + " from the overlay" : "rtss-osd: RTSS did not take the change from the overlay");
        if (_window is not null)
        {
            Render();
        }
    }
}

using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// The RTSS statistics row of the home screen (I32): A shows or hides RTSS's
/// statistics over the game. Only while a stream session is on, because the session's snapshot
/// (<see cref="RtssOsdModule"/>) is what puts them back as they were at the end (P2).
/// </summary>
public sealed partial class OverlaySession
{
    private TimeSpan _nextOsdRead;

    private async Task RefreshRtssOsdAsync(SessionStatus status)
    {
        if (status.Kind != SessionStatusKind.Active)
        {
            _screen.Model.ShowRtssOsd(null);
            _nextOsdRead = TimeSpan.Zero;
            return;
        }

        // Like the RTSS warning: it lists the running programs, so never more often than every 2 s (P13).
        if (_clock.Elapsed >= _nextOsdRead)
        {
            _nextOsdRead = _clock.Elapsed + _rtssInterval;
            _screen.Model.ShowRtssOsd(await _host.ReadRtssOsdAsync());
        }
    }

    private async Task ToggleRtssOsdAsync()
    {
        if (_screen.Model.RtssOsd is not { } before)
        {
            return;
        }

        _screen.Busy = true;
        _screen.Render();

        bool? after = await _host.SetRtssOsdAsync(!before);
        bool changed = after == !before;
        _screen.Busy = false;
        _screen.Model.ShowRtssOsd(after);
        _nextOsdRead = _clock.Elapsed + _rtssInterval;
        _screen.Say(changed ? OverlayNoteKind.Ok : OverlayNoteKind.Warn, !changed ? "Overlay.RtssOsd.Failed" : after == true ? "Overlay.RtssOsd.TurnedOn" : "Overlay.RtssOsd.TurnedOff");
        _host.Log(
            changed ? DiagnosticLevel.Info : DiagnosticLevel.Warning,
            "overlay",
            changed ? DiagnosticEvents.RtssOsdChanged : DiagnosticEvents.RtssOsdRefused,
            changed ? "rtss-osd: statistics " + (after == true ? "on" : "off") + " from the overlay" : "rtss-osd: RTSS did not take the change from the overlay");
        if (_screen.Window is not null)
        {
            _screen.Render();
        }
    }
}

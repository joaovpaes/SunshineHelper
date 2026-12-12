using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// The "RTSS is closed" row of the home screen (E27b), behind the switch <c>overlay.rtssWarning</c>:
/// only while the profile in use caps the frame rate. A starts RTSS without administrator.
/// </summary>
public sealed partial class OverlaySession
{
    /// <summary>It lists the running programs: never more often than this (P13).</summary>
    private static readonly TimeSpan _rtssInterval = TimeSpan.FromSeconds(2);

    /// <summary>How long RTSS has to show up after it was asked to start.</summary>
    private static readonly TimeSpan _rtssStartWait = TimeSpan.FromSeconds(2);

    private TimeSpan _nextRtssRead;

    private bool RtssWarningOn => new FeatureFlags(_host.Settings).IsEnabled(FeatureCatalog.RtssWarningKey);

    private async Task RefreshRtssAsync(SessionStatus status)
    {
        if (!RtssWarningOn || !CapsFrameRate(status))
        {
            _model.ShowRtss(RtssWarning.None);
            _nextRtssRead = TimeSpan.Zero;
            return;
        }

        if (_clock.Elapsed >= _nextRtssRead)
        {
            _nextRtssRead = _clock.Elapsed + _rtssInterval;
            _model.ShowRtss(await _host.ReadRtssAsync());
        }
    }

    private bool CapsFrameRate(SessionStatus status)
    {
        if (status.Kind != SessionStatusKind.Active)
        {
            return false;
        }

        if (status.Active is { } active)
        {
            return active.Environment.FpsLimit is > 0;
        }

        // A session from before ADR 0018 only says which profile it is.
        return _host.Settings.Current.Profiles.Any(profile =>
            string.Equals(profile.Id, status.ProfileId, StringComparison.Ordinal) && profile.Display.FpsLimit.Mode != ProfileValueMode.Leave);
    }

    private async Task OpenRtssAsync()
    {
        _busy = true;
        _note = Text("Overlay.Rtss.Opening");
        _noteKind = OverlayNoteKind.Info;
        Render();

        bool asked = await _host.OpenRtssAsync();
        if (asked)
        {
            await _clock.Delay(_rtssStartWait);
        }

        RtssWarning after = await _host.ReadRtssAsync();
        bool open = asked && after == RtssWarning.None;
        _busy = false;
        _model.ShowRtss(after);
        _note = Text(open ? "Overlay.Rtss.Opened" : "Overlay.Rtss.Failed");
        _noteKind = open ? OverlayNoteKind.Ok : OverlayNoteKind.Warn;
        _host.Log(
            open ? DiagnosticLevel.Info : DiagnosticLevel.Warning,
            "overlay",
            open ? "RTSS opened from the overlay" : "RTSS did not open from the overlay; the request was " + (asked ? "accepted" : "refused"));
        if (_window is not null)
        {
            Render();
        }
    }
}

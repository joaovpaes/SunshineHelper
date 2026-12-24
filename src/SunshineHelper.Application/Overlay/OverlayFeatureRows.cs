using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// The rows that show and change something outside the session's profile (ROADMAP REF2e). They moved out of
/// <see cref="OverlaySession"/> without changing what they do. Everything here runs on the overlay's thread.
/// <list type="bullet">
/// <item>"RTSS is closed" on the home screen (E27b): only while the profile in use caps the frame rate. A starts RTSS
/// without administrator.</item>
/// <item>The RTSS statistics (I32): A shows or hides RTSS's statistics over the game. Only while a stream session is
/// on, because the session's snapshot (<see cref="RtssOsdModule"/>) is what puts them back as they were at the end (P2).</item>
/// <item>The Mouse row of the "Settings and features" tab (I41b, docs/adr/0066-ocultar-o-mouse-na-transmissao.md),
/// behind the switch <c>transitions.hideCursor</c>: A shows or hides the pointer for this session. Only while a stream
/// session is on, because the session's snapshot (<see cref="Transitions.HideCursorModule"/>) reloads the person's
/// pointers at the end whatever the row did (P2). Reading the state costs nothing: it is what this app did, not a
/// question to Windows.</item>
/// </list>
/// </summary>
internal sealed class OverlayFeatureRows
{
    /// <summary>It lists the running programs: never more often than this (P13).</summary>
    private static readonly TimeSpan _rtssInterval = TimeSpan.FromSeconds(2);

    /// <summary>How long RTSS has to show up after it was asked to start.</summary>
    private static readonly TimeSpan _rtssStartWait = TimeSpan.FromSeconds(2);

    private readonly IOverlayServices _host;
    private readonly IOverlayClock _clock;
    private readonly OverlayPresenter _screen;
    private TimeSpan _nextRtssRead;
    private TimeSpan _nextOsdRead;

    public OverlayFeatureRows(IOverlayServices host, IOverlayClock clock, OverlayPresenter screen)
    {
        _host = host;
        _clock = clock;
        _screen = screen;
    }

    public bool HideCursorOn => new FeatureFlags(_host.Settings).IsEnabled(FeatureCatalog.HideCursorKey);

    /// <summary>A new opening: RTSS is asked again at the first look.</summary>
    public void Begin()
    {
        _nextRtssRead = TimeSpan.Zero;
        _nextOsdRead = TimeSpan.Zero;
    }

    public async Task RefreshRtssAsync(SessionStatus status)
    {
        if (!CapsFrameRate(status))
        {
            _screen.Model.ShowRtss(RtssWarning.None);
            _nextRtssRead = TimeSpan.Zero;
            return;
        }

        if (_clock.Elapsed >= _nextRtssRead)
        {
            _nextRtssRead = _clock.Elapsed + _rtssInterval;
            _screen.Model.ShowRtss(await _host.ReadRtssAsync());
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

    public async Task OpenRtssAsync()
    {
        _screen.Busy = true;
        _screen.Say(OverlayNoteKind.Info, "Overlay.Rtss.Opening");
        _screen.Render();

        bool asked = await _host.OpenRtssAsync();
        if (asked)
        {
            await _clock.Delay(_rtssStartWait);
        }

        RtssWarning after = await _host.ReadRtssAsync();
        bool open = asked && after == RtssWarning.None;
        _screen.Busy = false;
        _screen.Model.ShowRtss(after);
        _screen.Say(open ? OverlayNoteKind.Ok : OverlayNoteKind.Warn, open ? "Overlay.Rtss.Opened" : "Overlay.Rtss.Failed");
        _host.Log(
            open ? DiagnosticLevel.Info : DiagnosticLevel.Warning,
            "overlay",
            open ? "RTSS opened from the overlay" : "RTSS did not open from the overlay; the request was " + (asked ? "accepted" : "refused"));
        if (_screen.Window is not null)
        {
            _screen.Render();
        }
    }

    public async Task RefreshRtssOsdAsync(SessionStatus status)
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

    public async Task ToggleRtssOsdAsync()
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

    public void RefreshCursor(SessionStatus status) =>
        _screen.Model.ShowCursor(HideCursorOn && status.Kind == SessionStatusKind.Active ? _host.CursorHidden : null);

    public async Task ToggleMouseAsync()
    {
        if (_screen.Model.CursorHidden is not { } before)
        {
            return;
        }

        _screen.Busy = true;
        _screen.Render();

        bool? after = await _host.SetCursorHiddenAsync(!before);
        bool changed = after == !before;
        _screen.Busy = false;
        _screen.Model.ShowCursor(after);
        _screen.Say(changed ? OverlayNoteKind.Ok : OverlayNoteKind.Warn, !changed ? "Overlay.Mouse.Failed" : after == true ? "Overlay.Mouse.Hidden" : "Overlay.Mouse.Shown");
        _host.Log(
            changed ? DiagnosticLevel.Info : DiagnosticLevel.Warning,
            "overlay",
            changed ? DiagnosticEvents.CursorChanged : DiagnosticEvents.CursorNotRestored,
            changed ? "cursor: " + (after == true ? "hidden" : "shown") + " from the overlay" : "cursor: Windows did not take the change from the overlay");
        if (_screen.Window is not null)
        {
            _screen.Render();
        }
    }
}

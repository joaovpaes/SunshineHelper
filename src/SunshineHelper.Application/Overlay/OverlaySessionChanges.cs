using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// What the overlay asks of the session (ROADMAP REF2d): apply another profile or a value changed by hand, and "Restore
/// now". It moved out of <see cref="OverlaySession"/> without changing what it does; the order of the calls and the log
/// lines are the same. Everything here runs on the overlay's thread.
/// </summary>
internal sealed class OverlaySessionChanges
{
    private readonly IOverlayServices _host;
    private readonly IOverlayDesktop _desktop;
    private readonly OverlayHostLog _log;
    private readonly OverlayPresenter _screen;
    private readonly OverlayFocus _focus;
    private int _streamEndsAtRestore;

    public OverlaySessionChanges(IOverlayServices host, IOverlayDesktop desktop, OverlayHostLog log, OverlayPresenter screen, OverlayFocus focus)
    {
        _host = host;
        _desktop = desktop;
        _log = log;
        _screen = screen;
        _focus = focus;
    }

    /// <summary>The session this opening found on disk; null until it is read.</summary>
    public string? SessionId { get; private set; }

    /// <summary>True while resolution, HDR or FPS are being changed or put back, here or by a new profile: the frame
    /// tally counts those waits apart (PV3).</summary>
    public bool ChangingDisplay { get; set; }

    /// <summary>The stream ended after the last "Restore now".</summary>
    public bool StreamEndedSinceRestore => _host.StreamEndCount != _streamEndsAtRestore;

    /// <summary>A new opening: the session is not known yet.</summary>
    public void Begin() => SessionId = null;

    public void SessionFound(string sessionId) => SessionId = sessionId;

    public async Task ApplyAsync()
    {
        var change = _screen.Model.PendingChange;
        if (change is null || SessionId is null)
        {
            _screen.Model.ChangeFinished(succeeded: false);
            return;
        }

        _screen.Busy = true;
        _screen.Say(OverlayNoteKind.Info, "Overlay.Applying");
        _screen.Render();
        int frontBefore = _desktop.GetForegroundProcessId();
        bool gameFrozen = _host.Pause.IsPaused;
        Resolution? screenBefore = _desktop.CurrentResolution();

        SessionChangeResult? result = null;
        string? error = null;
        ChangingDisplay = true;
        try
        {
            result = await _host.ChangeEnvironmentAsync(SessionId, change, CancellationToken.None);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            error = ex.Message;
        }
        finally
        {
            ChangingDisplay = false;
        }

        _screen.Busy = false;
        bool succeeded = result is { Status: SessionChangeStatus.Changed };
        _screen.Model.ChangeFinished(succeeded);
        CoverNewScreen(gameFrozen, screenBefore);

        _focus.QuietPlaynite("after the change");
        _focus.FollowChangeAsync(frontBefore).Observe(_log, "overlay", "follow front after change");
        _focus.TraceAsync("after the change").Observe(_log, "overlay", "trace front");

        string profileText = change.ProfileId ?? "-";
        if (result is { Status: SessionChangeStatus.Changed } done)
        {
            // What the start could not do no longer describes the PC.
            _screen.ClearStartNote();
            if (done.Notices.Count == 0)
            {
                _screen.Say(OverlayNoteKind.Ok, "Overlay.Applied");
                _host.Log(DiagnosticLevel.Info, "overlay", "change: done, profile '" + profileText + "'");
            }
            else
            {
                string problems = string.Join(" ", done.Problems);
                _screen.Say(OverlayNoteKind.Warn, "Overlay.AppliedWithWarnings", UserNotice.Join(done.Notices, _screen.Text));
                _host.Log(DiagnosticLevel.Warning, "overlay", "change: done with warnings, profile '" + profileText + "': " + problems);
            }
        }
        else
        {
            string reason = error ?? result?.ErrorMessage ?? string.Empty;
            _screen.Say(OverlayNoteKind.Warn, "Overlay.ChangeFailed");
            _host.Log(DiagnosticLevel.Warning, "overlay", "change: " + reason);
        }

        if (_screen.Window is not null)
        {
            _screen.Render();
        }
    }

    public async Task RestoreNowAsync()
    {
        _screen.Busy = true;
        _screen.Say(OverlayNoteKind.Info, "Overlay.Restoring");
        _screen.Render();

        bool gameFrozen = _host.Pause.IsPaused;
        Resolution? screenBefore = _desktop.CurrentResolution();

        string? error = null;
        _streamEndsAtRestore = _host.StreamEndCount;
        ChangingDisplay = true;
        try
        {
            var response = await _host.RestoreNowAsync(CancellationToken.None);
            if (!response.Ok)
            {
                error = response.Error ?? string.Empty;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            error = ex.Message;
        }
        finally
        {
            ChangingDisplay = false;
        }

        _screen.Busy = false;
        CoverNewScreen(gameFrozen, screenBefore);
        if (error is null)
        {
            _screen.Model.MarkRestored();
            _screen.ClearStartNote();
            _screen.ShowStatus(_screen.Text("Overlay.Status.Restored"), idle: true);
            _screen.Say(OverlayNoteKind.Ok, "Overlay.Restored");
            _host.Log(DiagnosticLevel.Info, "overlay", "restore now: done");
        }
        else
        {
            _screen.Say(OverlayNoteKind.Warn, "Overlay.RestoreFailed");
            _host.Log(DiagnosticLevel.Warning, "overlay", "restore now: " + error);
        }

        if (_screen.Window is not null)
        {
            _screen.Render();
        }
    }

    /// <summary>A frozen game cannot redraw at a new resolution: it stays at the old size and the rest of the screen would
    /// show what is under it (D-OVERLAY-RESOLUCAO-CONGELADO). Judged by the screen itself, so a resolution the driver
    /// refused covers nothing.</summary>
    private void CoverNewScreen(bool gameFrozen, Resolution? screenBefore)
    {
        if (!gameFrozen || _desktop.CurrentResolution() == screenBefore || _screen.Window is not { } window)
        {
            return;
        }

        _host.Log(DiagnosticLevel.Info, "overlay", window.CoverBehind()
            ? "the resolution changed with the game frozen: the picture of the game stays"
            : "the resolution changed with the game frozen: covering what is behind the overlay");
    }
}

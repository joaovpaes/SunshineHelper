using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Pause;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// The pause of the game while the overlay is open (docs/adr/0019-pausar-o-jogo-e-combos-menos-intrusivos.md,
/// ROADMAP Q1): when to ask <see cref="GamePauseService"/> to freeze it, when to let it run again,
/// the 10-minute limit and keeping it frozen behind another window after the overlay closed. It
/// moved out of the overlay host without changing what it does; the order of the calls and the
/// log lines are the same. Everything here runs on the overlay's thread.
/// </summary>
public sealed class OverlayFreeze
{
    private static readonly TimeSpan _holdInterval = TimeSpan.FromSeconds(1);

    private readonly IOverlayServices _host;
    private readonly IOverlayDesktop _desktop;
    private readonly IOverlayClock _clock;
    private readonly Func<bool> _overlayGone;
    private readonly IOverlayTicker _holdTimer;
    private bool _holding;
    private bool _checkingHold;
    private TimeSpan? _pausedSince;

    /// <param name="host">The app's services (the pause service and the log).</param>
    /// <param name="desktop">The window in front.</param>
    /// <param name="clock">The time; the timer that watches the game kept paused is made here.</param>
    /// <param name="overlayGone">True when the overlay is not on screen and not closing.</param>
    public OverlayFreeze(IOverlayServices host, IOverlayDesktop desktop, IOverlayClock clock, Func<bool> overlayGone)
    {
        _host = host;
        _desktop = desktop;
        _clock = clock;
        _overlayGone = overlayGone;
        _holdTimer = clock.CreateTicker(_holdInterval);
        var log = new OverlayHostLog(host);
        _holdTimer.Tick += () => CheckHeldAsync().Observe(log, "pause", "check the game kept paused");
    }

    /// <summary>The overlay asked for the game to be paused in this opening (and has not let it
    /// run again yet).</summary>
    public bool Requested { get; private set; }

    /// <summary>Starts an opening of the overlay. A game kept paused while another window is in
    /// front (A on the Windows screen) is already frozen: the overlay does not pause the window in
    /// front now on top of it. Returns true in that case.</summary>
    public bool BeginOpen()
    {
        bool holding = _holding && _host.Pause.IsPaused;
        Requested = !holding;
        _pausedSince = null;
        return holding;
    }

    /// <summary>Pauses the game that was in front when the overlay opened (the service decides
    /// whether it may, and logs why not). The text of how it went goes to <paramref name="report"/>.</summary>
    /// <returns>What the service answered; null when it failed with an error.</returns>
    /// <param name="bringForward">This app's process when the same run of the administrator task should also
    /// bring the overlay to the front; null otherwise.</param>
    public async Task<PauseOutcome?> PauseAsync(ForegroundWindow target, TaskCompletionSource<string> report, ProcessIdentity? bringForward = null)
    {
        try
        {
            PauseOutcome outcome = bringForward is null
                ? await _host.Pause.PauseWithDetailAsync(target, CancellationToken.None)
                : await _host.Pause.PauseAndBringForwardAsync(target, bringForward, CancellationToken.None);
            report.TrySetResult(OverlayOpenReport.PauseText(outcome));
            if (outcome.Result == PauseResult.Paused)
            {
                _pausedSince = _clock.Elapsed;
            }

            return outcome;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            report.TrySetResult("error");
            _host.Log(DiagnosticLevel.Warning, "pause", "failed: " + ex.Message);
            return null;
        }
    }

    /// <summary>The overlay is closing: lets the game run again when this opening paused it.</summary>
    public async Task ResumeOnCloseAsync()
    {
        if (Requested)
        {
            Forget();
            await ResumeAsync("overlay closed");
        }
    }

    /// <summary>The game is about to be brought to the front or closed from the overlay: stops
    /// keeping it paused and lets it run again, because a frozen program does not take the focus
    /// or answer a request to close.</summary>
    public async Task ReleaseAsync(string why)
    {
        StopHolding();
        Forget();
        await ResumeAsync(why);
    }

    /// <summary>The overlay closes on another window while the game is paused: the game stays
    /// frozen until it is back in front, 10 minutes pass or the stream ends.</summary>
    public void Hold(string inFront)
    {
        Forget();
        _holding = true;
        _holdTimer.Start();
        _host.Log(
            DiagnosticLevel.Info,
            "pause",
            "the game stays paused while '" + inFront + "' is in front; it runs again when the game is back in front, after 10 minutes of pause or when the stream ends");
    }

    /// <summary>The 10-minute limit of the pause, checked once a second while the overlay is open.
    /// True when the game ran again because of it.</summary>
    public async Task<bool> CheckLimitAsync()
    {
        if (_pausedSince is not { } since || _clock.Elapsed - since < GamePauseService.MaxPause)
        {
            return false;
        }

        _pausedSince = null;
        try
        {
            return await _host.Pause.ResumeIfExpiredAsync(CancellationToken.None) == ResumeResult.Resumed;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _host.Log(DiagnosticLevel.Warning, "pause", "resume failed: " + ex.Message);
            return false;
        }
    }

    private void Forget()
    {
        Requested = false;
        _pausedSince = null;
    }

    private async Task ResumeAsync(string why)
    {
        try
        {
            await _host.Pause.ResumeAsync(why, CancellationToken.None);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _host.Log(DiagnosticLevel.Warning, "pause", "resume failed: " + ex.Message);
        }
    }

    private void StopHolding()
    {
        _holding = false;
        _holdTimer.Stop();
    }

    /// <summary>Once a second while a game is kept paused behind another window: the 10-minute
    /// limit, and, with the overlay closed, whether the game is in front again (A on the Windows
    /// screen, Alt+Tab or the mouse on the PC). The stream ending, the app closing and the
    /// close-game combo already let it run again on their own.</summary>
    private async Task CheckHeldAsync()
    {
        if (_checkingHold)
        {
            return;
        }

        if (!_holding || !_host.Pause.IsPaused)
        {
            StopHolding();
            return;
        }

        _checkingHold = true;
        try
        {
            if (await _host.Pause.ResumeIfExpiredAsync(CancellationToken.None) != ResumeResult.Resumed && _overlayGone())
            {
                await _host.Pause.ResumeIfInFrontAsync(_desktop.GetForegroundProcessId(), CancellationToken.None);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _host.Log(DiagnosticLevel.Warning, "pause", "could not check the game kept paused: " + ex.Message);
        }
        finally
        {
            _checkingHold = false;
        }

        if (!_host.Pause.IsPaused)
        {
            StopHolding();
        }
    }
}

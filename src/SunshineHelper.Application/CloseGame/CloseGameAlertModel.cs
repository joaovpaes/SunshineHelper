using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.CloseGame;

/// <summary>What the on-screen alert of the close-game combo is doing.</summary>
public enum CloseGameAlertKind
{
    /// <summary>Nothing on screen.</summary>
    Hidden,

    /// <summary>The combo is held and the bar fills up to the hold time.</summary>
    Holding,

    /// <summary>The combo was let go before its time ("cancelled"), shown for a moment.</summary>
    Cancelled,

    /// <summary>The hold is complete and the game is being asked to close.</summary>
    Working,

    /// <summary>How the round ended, shown for a few seconds.</summary>
    Result,

    /// <summary>"End session" is closing the game and Playnite (I43a).</summary>
    EndingSession,

    /// <summary>Why "End session" stopped halfway, shown for a few seconds.</summary>
    EndSessionStopped,
}

/// <summary>One picture of the alert for the window to draw.</summary>
/// <param name="Kind">What to draw.</param>
/// <param name="GameName">The program in front when the hold began, when known.</param>
/// <param name="Progress">0 to 1, how much of the hold time has passed (<see cref="CloseGameAlertKind.Holding"/>).</param>
/// <param name="Result">How the round ended (<see cref="CloseGameAlertKind.Result"/>).</param>
/// <param name="FromOverlay">True when the round was asked on the overlay (E19c-2): the hints speak of
/// the overlay and not of the combo.</param>
/// <param name="Combo">The buttons of the combo being held, to draw their glyphs in the hint.</param>
/// <param name="Remaining">How long the hold still takes, so the bar can move on its own up to the end.</param>
/// <param name="EndSession">Why ending the session stopped (<see cref="CloseGameAlertKind.EndSessionStopped"/>).</param>
public sealed record CloseGameAlertView(
    CloseGameAlertKind Kind,
    string? GameName = null,
    double Progress = 0,
    CloseGameResult Result = CloseGameResult.Disabled,
    bool FromOverlay = false,
    GamepadButtons Combo = GamepadButtons.None,
    TimeSpan Remaining = default,
    EndSessionResult EndSession = EndSessionResult.Ended)
{
    public static CloseGameAlertView Hidden { get; } = new(CloseGameAlertKind.Hidden);
}

/// <summary>
/// The rules of the alert shown while the close-game combo is held (top right of the screen,
/// docs/adr/0016-fechar-jogo-pelo-controle.md). Pure and thread-safe: the controller loop feeds
/// it the hold events and the outcome of the round, and the window asks for a
/// <see cref="Snapshot"/> on a timer. No window, no Windows.
/// </summary>
/// <remarks>
/// <para>It appears only after <see cref="ShowAfter"/> of holding, so a quick press in the game
/// does not make it flash. If the hold stops before that, nothing was ever shown and nothing is.
/// If it stops later, "cancelled" stays for <see cref="CancelledFor"/>.</para>
/// <para>The outcome decides what is worth saying: results the user can act on or wonder about
/// (closed, did not close, protected, needs administrator) are shown for
/// <see cref="ResultFor"/>; the rest (turned off, no stream, ignored because a round is
/// running or cooling down, no window) stay out of the way and only reach the log.</para>
/// </remarks>
public sealed class CloseGameAlertModel
{
    /// <summary>How long the combo must be held before the alert shows.</summary>
    public static readonly TimeSpan ShowAfter = TimeSpan.FromMilliseconds(500);

    /// <summary>How long "cancelled" stays.</summary>
    public static readonly TimeSpan CancelledFor = TimeSpan.FromMilliseconds(1500);

    /// <summary>How long a result stays.</summary>
    public static readonly TimeSpan ResultFor = TimeSpan.FromSeconds(4);

    /// <summary>The longest the alert waits for the outcome of a round before giving up (the
    /// round has its own timeouts; this only keeps a lost answer from leaving it on screen).</summary>
    public static readonly TimeSpan WorkingFor = TimeSpan.FromSeconds(30);

    /// <summary>The same for "End session": longer than all its own limits together. The window of the game may go just before the
    /// limit of a game that keeps it, and only then its own time begins (CE1).</summary>
    public static readonly TimeSpan EndingFor = LeavingGameRule.RequestHolds + EndSessionService.GameLeavingTimeout + EndSessionService.RecordTimeout + EndSessionService.PlayniteTimeout + TimeSpan.FromSeconds(10);

    /// <summary>How long the reason "End session" stopped stays: two sentences to read from the couch.</summary>
    public static readonly TimeSpan EndSessionStoppedFor = TimeSpan.FromSeconds(8);

    private readonly TimeProvider _time;
    private readonly Lock _gate = new();

    private Phase _phase;
    private long _since;
    private TimeSpan _hold;
    private string? _gameName;
    private CloseGameResult _result;
    private bool _fromOverlay;
    private GamepadButtons _combo;
    private EndSessionResult _endSession;
    private bool _covered;

    public CloseGameAlertModel(TimeProvider? timeProvider = null)
    {
        _time = timeProvider ?? TimeProvider.System;
    }

    /// <summary>Raised (on the caller's thread, outside the lock) when the picture may have
    /// changed because of an event. The window also asks again on its timer, because the bar
    /// and the timeouts move with time.</summary>
    public event Action? Changed;

    /// <summary>The combo started being held. <paramref name="gameName"/> is the program in
    /// front, or null when it is not known. <paramref name="combo"/> is what is being held.</summary>
    public void HoldStarted(string? gameName, TimeSpan hold, GamepadButtons combo = GamepadButtons.None)
    {
        lock (_gate)
        {
            _phase = Phase.Holding;
            _since = _time.GetTimestamp();
            _hold = hold;
            _gameName = gameName;
            _fromOverlay = false;
            _combo = combo;
        }

        Changed?.Invoke();
    }

    /// <summary>A round started from the overlay (E19c-2): there is no hold, so it goes straight to
    /// "working". <paramref name="gameName"/> is null when the game is not known yet.</summary>
    public void RoundStartedFromOverlay(string? gameName)
    {
        lock (_gate)
        {
            _phase = Phase.Working;
            _since = _time.GetTimestamp();
            _gameName = gameName;
            _fromOverlay = true;
        }

        Changed?.Invoke();
    }

    /// <summary>"End session" was confirmed on the overlay (I43a). <paramref name="covered"/>: the curtain says it is
    /// under way (I43b), so this card stays away until there is a reason to give.</summary>
    public void EndSessionStarted(bool covered = false)
    {
        lock (_gate)
        {
            _phase = Phase.EndingSession;
            _covered = covered;
            _since = _time.GetTimestamp();
            _gameName = null;
        }

        Changed?.Invoke();
    }

    /// <summary>"End session" finished: only a stop that leaves the stream on is worth saying. A combo held meanwhile
    /// keeps the card.</summary>
    public void EndSessionCompleted(EndSessionOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);

        lock (_gate)
        {
            if (_phase != Phase.EndingSession)
            {
                return;
            }

            _phase = outcome.Result is EndSessionResult.Ended or EndSessionResult.NoSession or EndSessionResult.GameKept or EndSessionResult.StreamKept ? Phase.Hidden : Phase.EndSessionStopped;
            _since = _time.GetTimestamp();
            _gameName = outcome.ProcessName;
            _endSession = outcome.Result;
        }

        Changed?.Invoke();
    }

    /// <summary>The hold stopped before its time.</summary>
    public void HoldCancelled()
    {
        lock (_gate)
        {
            if (_phase != Phase.Holding)
            {
                return;
            }

            // Only a hold that was already on screen is worth a "cancelled".
            bool wasShown = HeldFor() >= ShowAfter;
            _phase = wasShown ? Phase.Cancelled : Phase.Hidden;
            _since = _time.GetTimestamp();
        }

        Changed?.Invoke();
    }

    /// <summary>The hold reached its time: the round is running now.</summary>
    public void HoldCompleted()
    {
        lock (_gate)
        {
            if (_phase != Phase.Holding)
            {
                return;
            }

            _phase = Phase.Working;
            _since = _time.GetTimestamp();
        }

        Changed?.Invoke();
    }

    /// <summary>The round ended with <paramref name="outcome"/>.</summary>
    public void Completed(CloseGameOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);

        lock (_gate)
        {
            if (_phase != Phase.Working)
            {
                return;
            }

            if (outcome.OnCurtain || !IsWorthShowing(outcome.Result, _fromOverlay))
            {
                _phase = Phase.Hidden;
            }
            else
            {
                _phase = Phase.Result;
                _result = outcome.Result;
                _since = _time.GetTimestamp();
                _gameName = outcome.ProcessName ?? _gameName;
            }
        }

        Changed?.Invoke();
    }

    /// <summary>The game that "did not close" exited on its own afterwards
    /// (<see cref="CloseGameService.WatchLateExitAsync"/>), or was ended for being stuck
    /// (<see cref="CloseGameService.StuckSettled"/>): the alert says so, unless a new hold or round is on screen.</summary>
    public void ClosedLate(string? gameName, CloseGameResult result = CloseGameResult.Closed)
    {
        lock (_gate)
        {
            if (_phase is Phase.Holding or Phase.Working or Phase.EndingSession)
            {
                return;
            }

            _phase = Phase.Result;
            _result = result;
            _since = _time.GetTimestamp();
            _gameName = gameName ?? _gameName;
        }

        Changed?.Invoke();
    }

    /// <summary>The stream ended: whatever was on screen goes away.</summary>
    public void Reset()
    {
        lock (_gate)
        {
            if (_phase == Phase.Hidden)
            {
                return;
            }

            _phase = Phase.Hidden;
        }

        Changed?.Invoke();
    }

    /// <summary>True while the model is in the middle of something, even when nothing shows
    /// yet (a hold in its first <see cref="ShowAfter"/>). The window's timer must keep running
    /// then: it is what makes the alert appear once the half second has passed. Call
    /// <see cref="Snapshot"/> first, so a finished "cancelled", "working" or result has already
    /// expired.</summary>
    public bool IsActive
    {
        get
        {
            lock (_gate)
            {
                return _phase != Phase.Hidden;
            }
        }
    }

    /// <summary>The picture right now, with the timeouts applied.</summary>
    public CloseGameAlertView Snapshot()
    {
        lock (_gate)
        {
            TimeSpan elapsed = HeldFor();
            switch (_phase)
            {
                case Phase.Holding:
                    if (elapsed < ShowAfter)
                    {
                        return CloseGameAlertView.Hidden;
                    }

                    double progress = _hold <= TimeSpan.Zero ? 1 : Math.Clamp(elapsed / _hold, 0, 1);
                    TimeSpan left = elapsed < _hold ? _hold - elapsed : TimeSpan.Zero;
                    return new CloseGameAlertView(CloseGameAlertKind.Holding, _gameName, progress, Combo: _combo, Remaining: left);

                case Phase.Cancelled:
                    return Expire(elapsed, CancelledFor, new CloseGameAlertView(CloseGameAlertKind.Cancelled, _gameName));

                case Phase.Working:
                    return Expire(elapsed, WorkingFor, new CloseGameAlertView(CloseGameAlertKind.Working, _gameName, 1, FromOverlay: _fromOverlay));

                case Phase.Result:
                    return Expire(elapsed, ResultFor, new CloseGameAlertView(CloseGameAlertKind.Result, _gameName, 1, _result, _fromOverlay));

                case Phase.EndingSession:
                    return Expire(elapsed, EndingFor, _covered ? CloseGameAlertView.Hidden : new CloseGameAlertView(CloseGameAlertKind.EndingSession, Progress: 1));

                case Phase.EndSessionStopped:
                    return Expire(elapsed, EndSessionStoppedFor, new CloseGameAlertView(CloseGameAlertKind.EndSessionStopped, _gameName, EndSession: _endSession));

                default:
                    return CloseGameAlertView.Hidden;
            }
        }
    }

    /// <summary>From the overlay the person chose it on purpose, so "no game found", "no stream" and
    /// "still closing the last one" are worth saying too: nothing else is on screen to say it.</summary>
    private static bool IsWorthShowing(CloseGameResult result, bool fromOverlay) =>
        (fromOverlay && result is CloseGameResult.NoTarget or CloseGameResult.NoSession or CloseGameResult.Busy)
        || result is
        CloseGameResult.Closed
        or CloseGameResult.AwaitingConfirmation
        or CloseGameResult.Forced
        or CloseGameResult.Protected
        or CloseGameResult.AmbiguousTarget
        or CloseGameResult.NotInspectable
        or CloseGameResult.AccessDenied
        or CloseGameResult.ForceFailed;

    private TimeSpan HeldFor() => _time.GetElapsedTime(_since);

    private CloseGameAlertView Expire(TimeSpan elapsed, TimeSpan limit, CloseGameAlertView view)
    {
        if (elapsed < limit)
        {
            return view;
        }

        _phase = Phase.Hidden;
        return CloseGameAlertView.Hidden;
    }

    private enum Phase
    {
        Hidden,
        Holding,
        Cancelled,
        Working,
        Result,
        EndingSession,
        EndSessionStopped,
    }
}

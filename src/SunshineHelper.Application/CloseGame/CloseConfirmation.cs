using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.CloseGame;

/// <summary>
/// The memory of <see cref="CloseGameService"/> between one round and the next (ROADMAP REF10): the game that waits for a second
/// hold and until when, the pause after a round, and whether the session ended in the middle of one. The combo, the overlay, the
/// watch of a game that leaves late and the end of the session use it, from different threads: each method is one step, and
/// nothing else changes these values.
/// </summary>
internal sealed class CloseConfirmation
{
    private readonly TimeProvider _time;
    private readonly Lock _gate = new();

    /// <summary>How many times <see cref="Reset"/> ran, and its value when the current round
    /// began: a round that outlives the session must not leave a confirmation behind.</summary>
    private int _resets;
    private int _roundResets;
    private CloseGameService.Target? _pending;
    private DateTimeOffset _pendingUntil;
    private DateTimeOffset _cooldownUntil;

    public CloseConfirmation(TimeProvider time) => _time = time;

    /// <summary>The game waiting for a second hold, if any.</summary>
    public ProcessIdentity? Process
    {
        get
        {
            lock (_gate)
            {
                return _pending is not null && _time.GetUtcNow() < _pendingUntil ? _pending.Process : null;
            }
        }
    }

    /// <summary>A round begins that has nothing to do with the game that waits.</summary>
    public void BeginRound()
    {
        lock (_gate)
        {
            _roundResets = _resets;
        }
    }

    /// <summary>A round begins and takes the game that waits for it, so no other round can.</summary>
    /// <param name="heedCooldown">The pause after the last round holds this one back.</param>
    public Taken Take(bool heedCooldown)
    {
        DateTimeOffset now = _time.GetUtcNow();
        lock (_gate)
        {
            _roundResets = _resets;
            if (heedCooldown && now < _cooldownUntil)
            {
                return new Taken(null, null, CoolingDown: true);
            }

            CloseGameService.Target? pending = _pending;
            _pending = null;
            return pending is not null && now >= _pendingUntil
                ? new Taken(null, Expired: pending, CoolingDown: false)
                : new Taken(pending, null, CoolingDown: false);
        }
    }

    /// <summary>The game did not close: a second hold within <see cref="CloseGameService.ConfirmWindow"/> ends it.</summary>
    /// <returns>False when the session ended since the round began: nothing waits then.</returns>
    public bool WaitForSecondHold(CloseGameService.Target target)
    {
        lock (_gate)
        {
            if (_resets != _roundResets)
            {
                return false;
            }

            _pending = target;
            _pendingUntil = _time.GetUtcNow() + CloseGameService.ConfirmWindow;
            return true;
        }
    }

    /// <summary>What waits now, for whoever watches it leave on its own; null when nothing does.</summary>
    public Waiting? Look()
    {
        lock (_gate)
        {
            TimeSpan left = _pendingUntil - _time.GetUtcNow();
            return _pending is { } target && left > TimeSpan.Zero ? new Waiting(target, left, _resets) : null;
        }
    }

    /// <summary>The game of <paramref name="seen"/> left on its own: it no longer waits.</summary>
    /// <returns>False when a second hold already took the game (and says how it went), or the session ended.</returns>
    public bool Forget(Waiting seen)
    {
        lock (_gate)
        {
            if (!ReferenceEquals(_pending, seen.Target) || _resets != seen.Resets)
            {
                return false;
            }

            _pending = null;
            _pendingUntil = default;
            return true;
        }
    }

    /// <summary>The person said on the screen what to do with <paramref name="process"/>: no second hold waits for it.</summary>
    public void Answered(ProcessIdentity process)
    {
        lock (_gate)
        {
            if (_pending?.Process == process)
            {
                _pending = null;
                _pendingUntil = default;
            }
        }
    }

    public void StartCooldown()
    {
        lock (_gate)
        {
            _cooldownUntil = _time.GetUtcNow() + CloseGameService.Cooldown;
        }
    }

    /// <summary>The session ended: nothing waits, and nothing is held back.</summary>
    public void Reset()
    {
        lock (_gate)
        {
            _pending = null;
            _pendingUntil = default;
            _cooldownUntil = default;
            _resets++;
        }
    }

    /// <param name="Confirmed">The game this hold ends; null when none waited, or it waited too long.</param>
    /// <param name="Expired">The game that waited too long.</param>
    /// <param name="CoolingDown">The round is over before it began: the pause after the last one.</param>
    public readonly record struct Taken(CloseGameService.Target? Confirmed, CloseGameService.Target? Expired, bool CoolingDown);

    /// <param name="Target">The game.</param>
    /// <param name="Left">For how long it still waits.</param>
    /// <param name="Resets">Which session it belongs to.</param>
    public sealed record Waiting(CloseGameService.Target Target, TimeSpan Left, int Resets);
}

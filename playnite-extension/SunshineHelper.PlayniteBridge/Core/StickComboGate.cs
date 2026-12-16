using System;
using System.Collections.Generic;

namespace SunshineHelper.PlayniteBridge;

/// <summary>The two stick buttons of the overlay's combo (LS and RS).</summary>
internal enum StickKey
{
    Left,
    Right,
}

/// <summary>What to do with a press that reached the gate.</summary>
internal enum GateVerdict
{
    /// <summary>Let Playnite see it.</summary>
    Pass,

    /// <summary>Playnite never sees it (for now: <see cref="StickComboGate.Expire"/> may give it back).</summary>
    Swallow,
}

/// <summary>What to do with a release that reached the gate.</summary>
internal enum ReleaseAction
{
    Pass,
    Swallow,

    /// <summary>The press was held back and the stick is already up: the caller replays press and release.</summary>
    SwallowAndReplayTap,
}

/// <summary>
/// D-OVERLAY-PLAYNITE-ENTRADA (docs/adr/0035-extensao-do-playnite-em-csharp.md, adendo 3). Playnite acts on the
/// <b>press</b> of LS and of RS, so the overlay's combo (LS + RS) opened its filter panels before the overlay existed.
/// The gate holds the press of each stick back for <c>windowMs</c>: the other stick inside the window makes it the combo
/// and neither press nor release reaches Playnite; otherwise the press is given back by <see cref="Expire"/> (or, if the
/// stick is already up, <see cref="ReleaseAction.SwallowAndReplayTap"/>), as if nothing had been held. Pure: the caller
/// passes the time. Not thread-safe: Playnite's UI thread is the only caller.
/// </summary>
internal sealed class StickComboGate
{
    private readonly int _windowMs;
    private readonly State[] _state = new State[2];
    private readonly long[] _since = new long[2];

    public StickComboGate(int windowMs)
    {
        if (windowMs <= 0)
        {
            throw new ArgumentException("The window must be positive.", nameof(windowMs));
        }

        _windowMs = windowMs;
    }

    /// <summary>True while a press is held back, waiting for the other stick or for the window to end.</summary>
    public bool HasPending => _state[0] == State.Pending || _state[1] == State.Pending;

    public GateVerdict Press(StickKey key, long nowMs)
    {
        int me = (int)key;
        int other = 1 - me;
        switch (_state[me])
        {
            case State.Passed:
                return GateVerdict.Pass;
            case State.Pending:
            case State.Combo:
                return GateVerdict.Swallow;
        }

        switch (_state[other])
        {
            case State.Pending:
                _state[other] = State.Combo;
                _state[me] = State.Combo;
                return GateVerdict.Swallow;
            case State.Combo:
                _state[me] = State.Combo;
                return GateVerdict.Swallow;
            case State.Passed:
                // The other stick was already let through long ago: not a combo, and nothing to wait for.
                _state[me] = State.Passed;
                return GateVerdict.Pass;
            default:
                _state[me] = State.Pending;
                _since[me] = nowMs;
                return GateVerdict.Swallow;
        }
    }

    public ReleaseAction Release(StickKey key)
    {
        int me = (int)key;
        State was = _state[me];
        _state[me] = State.Idle;
        return was switch
        {
            State.Pending => ReleaseAction.SwallowAndReplayTap,
            State.Combo => ReleaseAction.Swallow,
            _ => ReleaseAction.Pass,
        };
    }

    /// <summary>The presses held back past the window: the caller replays each one to Playnite now.</summary>
    public IReadOnlyList<StickKey> Expire(long nowMs)
    {
        List<StickKey> due = [];
        for (int index = 0; index < _state.Length; index++)
        {
            if (_state[index] == State.Pending && nowMs - _since[index] >= _windowMs)
            {
                _state[index] = State.Passed;
                due.Add((StickKey)index);
            }
        }

        return due;
    }

    public void Reset()
    {
        _state[0] = State.Idle;
        _state[1] = State.Idle;
    }

    private enum State
    {
        Idle,
        Pending,
        Combo,
        Passed,
    }
}

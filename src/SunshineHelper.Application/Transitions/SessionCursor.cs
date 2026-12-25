namespace SunshineHelper.Application.Transitions;

/// <summary>
/// The mouse pointer during a stream session (I41, docs/adr/0066-ocultar-o-mouse-na-transmissao.md), shared by the
/// session's <see cref="HideCursorModule"/> and the "Mouse" row of the overlay (I41b). The row works only while the
/// session is <em>armed</em>: between a capture that will hide the pointer and the revert, the snapshot reloads the
/// person's pointers at the end whatever the row did (P2). Nothing here reads Windows: the state is what this app did.
/// </summary>
public sealed class SessionCursor
{
    private readonly ISystemCursor _cursor;
    private readonly Lock _gate = new();
    private bool _armed;
    private bool _hidden;
    private bool _lent;
    private bool _uncovered;

    public SessionCursor(ISystemCursor cursor)
    {
        ArgumentNullException.ThrowIfNull(cursor);

        _cursor = cursor;
    }

    /// <summary>True when the pointer is hidden, false when it shows; null while no session can undo a change.</summary>
    public bool? State
    {
        get
        {
            lock (_gate)
            {
                return _armed ? _hidden : null;
            }
        }
    }

    /// <summary>The session's snapshot noted that it will reload the pointers at the end.</summary>
    public void Arm()
    {
        lock (_gate)
        {
            _armed = true;
            _hidden = false;
            _lent = false;
            _uncovered = false;
        }
    }

    /// <summary>The session ended: the row goes dark until the next one.</summary>
    public void Disarm()
    {
        lock (_gate)
        {
            _armed = false;
            _lent = false;
            _uncovered = false;
        }
    }

    /// <summary>Swaps the pointers for see-through ones; false when Windows refused.</summary>
    public bool Hide()
    {
        lock (_gate)
        {
            return HideCore();
        }
    }

    /// <summary>Has Windows reload the person's pointers; false when Windows refused.</summary>
    public bool Restore()
    {
        lock (_gate)
        {
            return RestoreCore();
        }
    }

    /// <summary>The "Mouse" row: hides or shows the pointer and returns the state afterwards; null (and nothing done)
    /// while no session can undo it.</summary>
    public bool? Change(bool hidden)
    {
        lock (_gate)
        {
            if (!_armed)
            {
                return null;
            }

            _lent = false; // The person's own choice is kept.
            _uncovered = false;
            _ = hidden ? HideCore() : RestoreCore();
            return _hidden;
        }
    }

    /// <summary>Shows the pointer this session hid while the person answers a window that the controller does not reach
    /// (D-LAUNCHER-SEM-MOUSE); false when there was nothing to lend.</summary>
    public bool Lend()
    {
        lock (_gate)
        {
            _lent = _lent || (_armed && _hidden && RestoreCore());
            return _lent;
        }
    }

    /// <summary>Hides the pointer that <see cref="Lend"/> showed; false when it was not lent.</summary>
    public bool TakeBack()
    {
        lock (_gate)
        {
            bool lent = _lent;
            _lent = false;
            return lent && !_uncovered && HideCore();
        }
    }

    /// <summary>The desktop mode (ADR 0070): shows the pointer this session hid until <see cref="Cover"/>, whatever
    /// <see cref="TakeBack"/> says meanwhile.</summary>
    public void Uncover()
    {
        lock (_gate)
        {
            _uncovered = _armed && (_lent || (_hidden && RestoreCore()));
        }
    }

    /// <summary>Hides the pointer that <see cref="Uncover"/> showed, unless the person chose in the "Mouse" row, a store has it
    /// on loan or the session ended.</summary>
    public void Cover()
    {
        lock (_gate)
        {
            if (_uncovered && !_lent)
            {
                _ = HideCore();
            }

            _uncovered = false;
        }
    }

    private bool HideCore()
    {
        bool done = _cursor.Hide();
        if (done)
        {
            _hidden = true;
        }

        return done;
    }

    private bool RestoreCore()
    {
        bool done = _cursor.Restore();
        if (done)
        {
            _hidden = false;
        }

        return done;
    }
}

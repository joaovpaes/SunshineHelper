namespace SunshineHelper.Domain.Gamepad;

/// <summary>
/// Decides when a controller combo fires (docs/adr/0015-overlay-pelo-controle.md, "Máquina
/// de estados do combo"). Pure: the caller passes each reading with its own monotonic
/// timestamp, so tests drive it with made-up sequences and no clock or controller.
/// <para>Per controller: <b>Idle</b> → <b>Holding</b> (exactly a combo's buttons are down)
/// → fires <b>once</b> when the hold time is reached → <b>Waiting for release</b>, which
/// only goes back to Idle when every button of that combo is up. An extra button, letting
/// go of one, or the controller disconnecting cancels the count.</para>
/// <para><see cref="Step"/> also tells when a count starts and when it is cancelled, so the
/// screen can show the hold in progress (an alert while the close-game combo is held);
/// <see cref="Update"/> only tells when a combo fires.</para>
/// Not thread-safe: one reader thread calls it.
/// </summary>
public sealed class ComboDetector
{
    /// <summary>XInput reports at most four controllers.</summary>
    public const int MaxControllers = 4;

    private readonly ComboDefinition[] _combos;
    private readonly ControllerState[] _states = new ControllerState[MaxControllers];

    public ComboDetector(IEnumerable<ComboDefinition> combos)
    {
        ArgumentNullException.ThrowIfNull(combos);

        _combos = [.. combos];
        var seenMasks = new HashSet<GamepadButtons>();
        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var combo in _combos)
        {
            ArgumentNullException.ThrowIfNull(combo, nameof(combos));

            GamepadButtons mask = combo.Buttons & GamepadButtonMask.AllDigital;
            if (mask == GamepadButtons.None || mask != combo.Buttons)
            {
                throw new ArgumentException($"O combo '{combo.Id}' não tem botões válidos.", nameof(combos));
            }

            if (combo.Hold < TimeSpan.Zero)
            {
                throw new ArgumentException($"O combo '{combo.Id}' tem tempo de segurar negativo.", nameof(combos));
            }

            if (!seenMasks.Add(mask))
            {
                throw new ArgumentException($"Dois combos usam os mesmos botões ('{combo.Id}').", nameof(combos));
            }

            if (!seenIds.Add(combo.Id))
            {
                throw new ArgumentException($"Id de combo repetido: '{combo.Id}'.", nameof(combos));
            }
        }
    }

    /// <summary>Feeds one reading of controller <paramref name="controllerIndex"/> (0 to 3).
    /// Returns the combo that fired on this reading, or null. At most one combo can fire
    /// per reading, because a combo only counts when the buttons match it exactly and no
    /// two combos share the same buttons.</summary>
    public ComboDefinition? Update(int controllerIndex, GamepadButtons pressed, TimeSpan timestamp) =>
        Step(controllerIndex, pressed, timestamp).Fired;

    /// <summary>Feeds one reading like <see cref="Update"/> and returns everything that
    /// changed on it: a count cancelled, a count started, a combo fired. One reading can
    /// cancel one combo and start another (the buttons went straight from one combo to the
    /// other), and a combo with no hold time starts and fires on the same reading.</summary>
    public ComboTransition Step(int controllerIndex, GamepadButtons pressed, TimeSpan timestamp)
    {
        CheckIndex(controllerIndex);

        GamepadButtons mask = pressed & GamepadButtonMask.AllDigital;
        ref ControllerState state = ref _states[controllerIndex];
        ComboDefinition? cancelled = null;
        TimeSpan heldFor = TimeSpan.Zero;

        switch (state.Phase)
        {
            case Phase.WaitingRelease:
                if ((mask & state.Combo!.Buttons) != GamepadButtons.None)
                {
                    return default;
                }

                state = default;
                break;

            case Phase.Holding:
                if (mask == state.Combo!.Buttons)
                {
                    return new ComboTransition { Fired = FireIfDue(ref state, timestamp) };
                }

                // An extra button or a released one: the count is cancelled. The reading is
                // looked at again from Idle below, so it may start another combo's count.
                cancelled = state.Combo;
                heldFor = timestamp - state.Since;
                state = default;
                break;
        }

        foreach (var combo in _combos)
        {
            if (combo.Buttons == mask)
            {
                state = new ControllerState(Phase.Holding, combo, timestamp);
                return new ComboTransition
                {
                    Cancelled = cancelled,
                    CancelledAfter = heldFor,
                    Started = combo,
                    Fired = FireIfDue(ref state, timestamp),
                };
            }
        }

        return new ComboTransition { Cancelled = cancelled, CancelledAfter = heldFor };
    }

    /// <summary>The combo controller <paramref name="controllerIndex"/> is counting right
    /// now (held, not yet fired), or null.</summary>
    public ComboDefinition? Holding(int controllerIndex)
    {
        CheckIndex(controllerIndex);

        ControllerState state = _states[controllerIndex];
        return state.Phase == Phase.Holding ? state.Combo : null;
    }

    /// <summary>Controller <paramref name="controllerIndex"/> went away: whatever it was
    /// counting is cancelled and its state starts over. Returns the combo whose count was
    /// cancelled, or null if none was being counted.</summary>
    public ComboDefinition? Disconnect(int controllerIndex)
    {
        ComboDefinition? holding = Holding(controllerIndex);
        _states[controllerIndex] = default;
        return holding;
    }

    /// <summary>Forgets every controller's state (the session ended).</summary>
    public void Reset() => Array.Clear(_states);

    private static void CheckIndex(int controllerIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(controllerIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(controllerIndex, MaxControllers);
    }

    private static ComboDefinition? FireIfDue(ref ControllerState state, TimeSpan timestamp)
    {
        if (timestamp - state.Since < state.Combo!.Hold)
        {
            return null;
        }

        var fired = state.Combo;
        state = new ControllerState(Phase.WaitingRelease, fired, TimeSpan.Zero);
        return fired;
    }

    private enum Phase
    {
        Idle,
        Holding,
        WaitingRelease,
    }

    private readonly record struct ControllerState(Phase Phase, ComboDefinition? Combo, TimeSpan Since);
}

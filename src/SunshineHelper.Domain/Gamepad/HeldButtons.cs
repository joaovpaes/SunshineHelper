namespace SunshineHelper.Domain.Gamepad;

/// <summary>
/// The one rule for "the buttons were let go" (ROADMAP Q5, M8). Every place that waits for a
/// release asks here: the overlay before the game runs again (ADR 0019 and 0029), the combo
/// detector before it fires again (ADR 0015), and the combo recording (ADR 0020). Only the
/// known buttons count (<see cref="GamepadButtonMask.AllDigital"/>); any other bit of a reading
/// (Guide, reserved) is ignored everywhere in the same way.
/// </summary>
public static class HeldButtons
{
    /// <summary>The known buttons of a reading.</summary>
    public static GamepadButtons Digital(GamepadButtons held) => held & GamepadButtonMask.AllDigital;

    /// <summary>True when no known button is held.</summary>
    public static bool AllReleased(GamepadButtons held) => Digital(held) == GamepadButtons.None;

    /// <summary>True when none of <paramref name="buttons"/> is held (other buttons may be).</summary>
    public static bool AllReleased(GamepadButtons held, GamepadButtons buttons) =>
        (Digital(held) & buttons) == GamepadButtons.None;
}

/// <summary>
/// Turns readings into presses: a button counts once when it goes down, and a button already
/// held when the latch is reset only counts after it is let go and pressed again, so the button
/// that opened the overlay is not taken as a press (ADR 0029: input accepted only with the
/// buttons let go). Pure; one reader feeds it.
/// </summary>
public sealed class PressLatch
{
    /// <summary>The known buttons of the last reading.</summary>
    public GamepadButtons Held { get; private set; }

    /// <summary>Takes what is held right now as already pressed.</summary>
    public void Reset(GamepadButtons held) => Held = HeldButtons.Digital(held);

    /// <summary>Takes a reading and returns the buttons that went down since the last one.</summary>
    public GamepadButtons Feed(GamepadButtons held)
    {
        held = HeldButtons.Digital(held);
        GamepadButtons pressed = held & ~Held;
        Held = held;
        return pressed;
    }
}

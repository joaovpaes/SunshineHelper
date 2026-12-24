using SunshineHelper.Domain.Gamepad;

namespace SunshineHelper.Application.Controller;

/// <summary>What the controller asked the overlay to do, in the Xbox-style navigation the
/// author chose (docs/adr/0015-overlay-pelo-controle.md): A confirms, B goes back.</summary>
public enum NavInput
{
    Up,
    Down,
    Left,
    Right,

    /// <summary>The A button.</summary>
    Confirm,

    /// <summary>The B button.</summary>
    Back,

    /// <summary>The X button, a secondary action of the screen.</summary>
    X,

    /// <summary>The Y button, a secondary action of the screen.</summary>
    Y,

    /// <summary>The LB button: the tab on the left.</summary>
    PrevTab,

    /// <summary>The RB button: the tab on the right.</summary>
    NextTab,
}

/// <summary>
/// Turns "which buttons are held now" into navigation presses: each button press counts once
/// (not for as long as it is held), and the D-pad repeats while it is held, like a menu on a
/// console. Pure: the overlay feeds it a reading and a time on each tick.
/// </summary>
public sealed class GamepadNavigator
{
    /// <summary>How long a D-pad direction is held before it starts to repeat.</summary>
    public static readonly TimeSpan RepeatDelay = TimeSpan.FromMilliseconds(400);

    /// <summary>The time between repeats while a direction stays held.</summary>
    public static readonly TimeSpan RepeatInterval = TimeSpan.FromMilliseconds(120);

    private static readonly (GamepadButtons Button, NavInput Input)[] _directions =
    [
        (GamepadButtons.DPadUp, NavInput.Up),
        (GamepadButtons.DPadDown, NavInput.Down),
        (GamepadButtons.DPadLeft, NavInput.Left),
        (GamepadButtons.DPadRight, NavInput.Right),
    ];

    private static readonly (GamepadButtons Button, NavInput Input)[] _actions =
    [
        (GamepadButtons.A, NavInput.Confirm),
        (GamepadButtons.B, NavInput.Back),
        (GamepadButtons.X, NavInput.X),
        (GamepadButtons.Y, NavInput.Y),
        (GamepadButtons.LeftShoulder, NavInput.PrevTab),
        (GamepadButtons.RightShoulder, NavInput.NextTab),
    ];

    /// <summary>The buttons that only move through the menu: every tap counts, also within one frame. The others act, and
    /// count once in a frame: a second A would answer a question that was never on screen.</summary>
    private const GamepadButtons Moves = GamepadButtons.DPadUp | GamepadButtons.DPadDown | GamepadButtons.DPadLeft | GamepadButtons.DPadRight
        | GamepadButtons.LeftShoulder | GamepadButtons.RightShoulder;

    private readonly TimeSpan[] _nextRepeat = new TimeSpan[_directions.Length];
    private readonly PressLatch _latch = new();

    /// <summary>Takes what is held right now as already pressed, so the buttons still down
    /// when the overlay opens (the combo that opened it) do not count as presses, nor repeat until they are let go.</summary>
    public void Reset(GamepadButtons held)
    {
        _latch.Reset(held);
        Array.Fill(_nextRepeat, TimeSpan.MaxValue);
    }

    /// <summary>The presses since the last call, for a reader that only tells what is held: the repeats first, then the
    /// directions, then A, B, X, Y, LB, RB.</summary>
    public IReadOnlyList<NavInput> Update(GamepadButtons held, TimeSpan now) => Update(new GamepadChanges(held, []), now);

    /// <summary>Same as <see cref="Update(GamepadButtons, TimeSpan)"/>, with every time a button went down since the last
    /// call (<see cref="BackgroundGamepadSampler.Take(out GamepadChanges)"/>), in order. A direction repeats at most once in
    /// a call, and only while it is held: after a late frame, one already let go is not taken as held all along
    /// (D-OVERLAY-TOQUE-NA-PARADA).</summary>
    public IReadOnlyList<NavInput> Update(GamepadChanges changes, TimeSpan now)
    {
        GamepadButtons latched = _latch.Feed(changes.Held);
        GamepadButtons pressed = latched;
        foreach (GamepadButtons wentDown in changes.WentDown)
        {
            pressed |= HeldButtons.Digital(wentDown);
        }

        var presses = new List<NavInput>();
        for (int i = 0; i < _directions.Length; i++)
        {
            var (button, input) = _directions[i];
            if (!HeldButtons.AllReleased(pressed, button))
            {
                _nextRepeat[i] = now + RepeatDelay;
            }
            else if (!HeldButtons.AllReleased(_latch.Held, button) && now >= _nextRepeat[i])
            {
                presses.Add(input);
                _nextRepeat[i] = now + RepeatInterval;
            }
        }

        GamepadButtons counted = GamepadButtons.None;
        foreach (GamepadButtons wentDown in changes.WentDown)
        {
            Add(presses, wentDown & (Moves | ~counted));
            counted |= wentDown;
        }

        // What is held and no reading told: a reader without the history.
        Add(presses, latched & ~counted);
        return presses;
    }

    private static void Add(List<NavInput> presses, GamepadButtons buttons)
    {
        foreach (var (button, input) in _directions)
        {
            if (!HeldButtons.AllReleased(buttons, button))
            {
                presses.Add(input);
            }
        }

        foreach (var (button, input) in _actions)
        {
            if (!HeldButtons.AllReleased(buttons, button))
            {
                presses.Add(input);
            }
        }
    }
}

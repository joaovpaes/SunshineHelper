using SunshineHelper.Domain.Gamepad;

namespace SunshineHelper.Application.Controller;

/// <summary>
/// A controller that does what the script says (the <c>--ui-test</c> mode, ROADMAP TA5): slot 0 is
/// connected and holds the buttons last set; the other slots are not connected. Thread-safe: the
/// scenario sets the buttons on one thread and the overlay reads them on another.
/// </summary>
public sealed class ScriptedGamepadReader : IGamepadReader
{
    private int _buttons;

    /// <summary>Holds these buttons until the next call.</summary>
    public void Hold(GamepadButtons buttons) => Volatile.Write(ref _buttons, (int)buttons);

    /// <summary>Lets go of every button.</summary>
    public void Release() => Hold(GamepadButtons.None);

    public GamepadSample Read(int index) =>
        index == 0 ? new GamepadSample(true, (GamepadButtons)Volatile.Read(ref _buttons)) : new GamepadSample(false, GamepadButtons.None);
}

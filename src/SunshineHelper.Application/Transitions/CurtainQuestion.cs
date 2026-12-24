using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Transitions;

/// <summary>The question about a store the curtain has on screen, and the buttons that answer it (ROADMAP REF10).</summary>
internal sealed class CurtainQuestion
{
    private GamepadButtons? _heldBefore;

    /// <summary>The store of the question on screen: another one can come to the front before the person answers.</summary>
    public LiveStoreFacts? Store { get; private set; }

    public void Ask(LiveStoreFacts? store)
    {
        Store = store;
        _heldBefore = null;
    }

    public void Over() => Store = null;

    /// <summary>The buttons pressed since the last reading. One already held when the question appeared does not answer
    /// it.</summary>
    public GamepadButtons Pressed(GamepadButtons held)
    {
        GamepadButtons pressed = _heldBefore is { } before ? held & ~before : GamepadButtons.None;
        _heldBefore = held;
        return pressed;
    }
}

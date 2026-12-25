using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Transitions;

/// <summary>The question the curtain has on screen, about a store, the game that did not close or what keeps the stream open, or only its
/// way out, and the buttons that answer it (ROADMAP REF10, CE1, CE2, CE3).</summary>
internal sealed class CurtainQuestion
{
    private GamepadButtons? _heldBefore;
    private DateTimeOffset _answersFrom;

    /// <summary>The store of the question on screen: another one can come to the front before the person answers.</summary>
    public LiveStoreFacts? Store { get; private set; }

    /// <param name="store">The store it is about; null when it is about the game, or only the way out.</param>
    /// <param name="answersFrom">A press before this does not answer.</param>
    public void Ask(LiveStoreFacts? store, DateTimeOffset answersFrom)
    {
        Store = store;
        _heldBefore = null;
        _answersFrom = answersFrom;
    }

    public void Over() => Store = null;

    /// <summary>Nobody reads the controller for the question now: a button held when that is over is an old one.</summary>
    public void NotHeard() => _heldBefore = null;

    /// <summary>The buttons pressed since the last reading. One already held when the question appeared does not answer
    /// it.</summary>
    public GamepadButtons Pressed(GamepadButtons held, DateTimeOffset now)
    {
        GamepadButtons pressed = _heldBefore is { } before && now >= _answersFrom ? held & ~before : GamepadButtons.None;
        _heldBefore = held;
        return pressed;
    }
}

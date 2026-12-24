using SunshineHelper.Domain.Gamepad;

namespace SunshineHelper.Application.Controller;

/// <summary>What the thumbs did since the last frame of the overlay (D-OVERLAY-TOQUE-NA-PARADA): a frame can come up to a
/// second late, and by then a mask of buttons no longer tells how many times nor in which order they were pressed.</summary>
/// <param name="Held">The buttons down on the last reading. One already let go is not here.</param>
/// <param name="WentDown">The buttons that went down, in order: one entry for each reading that saw any.</param>
public readonly record struct GamepadChanges(GamepadButtons Held, IReadOnlyList<GamepadButtons> WentDown);

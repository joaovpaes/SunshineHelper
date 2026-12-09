using SunshineHelper.Domain.Gamepad;

namespace SunshineHelper.Application.Controller;

/// <summary>
/// Waits until no controller button is held. The overlay acts when a button goes down, so the
/// button that closes it (B, A on a shortcut, the combo) is still held at that moment; a game
/// that runs again or gets the focus back right then reads it as a press of its own. Keeping the
/// game paused, and without the focus, until every button is up stops that leak
/// (docs/adr/0019-pausar-o-jogo-e-combos-menos-intrusivos.md).
/// </summary>
public static class ButtonRelease
{
    /// <summary>Longest wait: a button held on purpose (or stuck) must not keep the game frozen.</summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

    /// <summary>How often the controller is read while waiting (one frame at 60 Hz).</summary>
    public static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(16);

    /// <summary>Waits until <paramref name="readHeld"/> reports no button (the rule of
    /// <see cref="HeldButtons.AllReleased(GamepadButtons)"/>).</summary>
    /// <param name="readHeld">The buttons held right now, on every controller.</param>
    /// <param name="now">A monotonic clock.</param>
    /// <param name="delay">Waits the given time (<see cref="Task.Delay(TimeSpan)"/> in the app).</param>
    /// <returns>True when every button was released; false when <see cref="Timeout"/> passed first.</returns>
    public static async Task<bool> WaitAsync(Func<GamepadButtons> readHeld, Func<TimeSpan> now, Func<TimeSpan, Task> delay)
    {
        ArgumentNullException.ThrowIfNull(readHeld);
        ArgumentNullException.ThrowIfNull(now);
        ArgumentNullException.ThrowIfNull(delay);

        TimeSpan deadline = now() + Timeout;
        while (!HeldButtons.AllReleased(readHeld()))
        {
            if (now() >= deadline)
            {
                return false;
            }

            await delay(PollInterval).ConfigureAwait(false);
        }

        return true;
    }
}

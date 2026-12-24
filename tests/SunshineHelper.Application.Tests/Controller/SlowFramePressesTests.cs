using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.Application.Tests.Controller;

/// <summary>D-OVERLAY-TOQUE-NA-PARADA: the overlay stops for up to a second when the screen mode changes. The controller is
/// read all along, so what the thumb did meanwhile counts as it was: every tap of a direction, in order, and no repeat of a
/// direction already let go. The reader and the navigator are the real ones, with a script in place of the thread.</summary>
public sealed class SlowFramePressesTests
{
    private const GamepadButtons Down = GamepadButtons.DPadDown;
    private const GamepadButtons Right = GamepadButtons.DPadRight;
    private const GamepadButtons None = GamepadButtons.None;

    private readonly ScriptedGamepadReader _reader = new();
    private readonly GamepadNavigator _navigator = new();

    /// <summary>Reads the controller every 4 ms, as the thread does, and answers what each frame counted.</summary>
    /// <param name="frames">When the overlay draws, in ms.</param>
    /// <param name="script">What is held from each moment on.</param>
    private List<NavInput[]> Play(int[] frames, params (int At, GamepadButtons Held)[] script)
    {
        using var sampler = new BackgroundGamepadSampler(_reader);
        _reader.Connect(0, None);
        sampler.Pump(TimeSpan.Zero);
        _navigator.Reset(sampler.Take());
        var counted = new List<NavInput[]>();
        for (int ms = 0; ms <= frames[^1]; ms += 4)
        {
            foreach (var (at, held) in script)
            {
                if (at == ms)
                {
                    _reader.Connect(0, held);
                }
            }

            sampler.Pump(TimeSpan.FromMilliseconds(ms));
            if (frames.Contains(ms))
            {
                _ = sampler.Take(out GamepadChanges changes);
                counted.Add([.. _navigator.Update(changes, TimeSpan.FromMilliseconds(ms))]);
            }
        }

        return counted;
    }

    [Fact]
    public void A_tap_counts_once_when_the_overlay_stops_right_after_it()
    {
        var counted = Play([0, 452, 468], (0, Down), (100, None));

        counted.ShouldBe([[NavInput.Down], [], []]);
    }

    [Fact]
    public void Two_taps_of_a_direction_within_a_stop_are_two_steps()
    {
        var counted = Play([0, 600, 616], (100, Right), (180, None), (300, Right), (380, None));

        counted.ShouldBe([[], [NavInput.Right, NavInput.Right], []]);
    }

    [Fact]
    public void The_order_of_the_buttons_within_a_stop_is_kept()
    {
        Play([0, 600], (100, GamepadButtons.A), (180, None), (300, Down), (380, None))[1]
            .ShouldBe([NavInput.Confirm, NavInput.Down]);
        Play([0, 600], (100, Down), (180, None), (300, GamepadButtons.A), (380, None))[1]
            .ShouldBe([NavInput.Down, NavInput.Confirm]);
    }

    [Theory]
    [InlineData(GamepadButtons.A, NavInput.Confirm)]
    [InlineData(GamepadButtons.B, NavInput.Back)]
    [InlineData(GamepadButtons.X, NavInput.X)]
    [InlineData(GamepadButtons.Y, NavInput.Y)]
    public void A_button_that_acts_counts_once_within_a_stop(GamepadButtons button, NavInput expected)
    {
        // The second A would answer a question that was never on screen ("Close the game?").
        Play([0, 600], (100, button), (180, None), (300, button), (380, None))[1].ShouldBe([expected]);
    }

    [Fact]
    public void Every_tap_of_a_tab_button_within_a_stop_counts()
    {
        Play([0, 600], (100, GamepadButtons.RightShoulder), (180, None), (300, GamepadButtons.RightShoulder), (380, None))[1]
            .ShouldBe([NavInput.NextTab, NavInput.NextTab]);
    }

    [Fact]
    public void A_direction_held_through_a_stop_repeats_once_when_the_overlay_is_back()
    {
        // Not once for each interval of the stop: a jump the person did not see coming would pass the item they want.
        var counted = Play([0, 900, 916, 1020], (0, Down));

        counted.ShouldBe([[NavInput.Down], [NavInput.Down], [], [NavInput.Down]]);
    }

    [Fact]
    public void A_direction_let_go_before_the_overlay_is_back_does_not_repeat()
    {
        var counted = Play([0, 900, 1320], (0, Down), (600, None));

        counted.ShouldBe([[NavInput.Down], [], []]);
    }

    [Fact]
    public void A_direction_still_held_after_two_taps_starts_to_repeat_from_the_frame_that_showed_them()
    {
        var counted = Play([0, 600, 996, 1000], (100, Right), (180, None), (300, Right));

        counted.ShouldBe([[], [NavInput.Right, NavInput.Right], [], [NavInput.Right]]);
    }

    [Fact]
    public void A_direction_held_when_the_overlay_opens_does_not_move_until_it_is_let_go()
    {
        _navigator.Reset(Down);

        _navigator.Update(Down, TimeSpan.FromSeconds(5)).ShouldBeEmpty();
        _navigator.Update(None, TimeSpan.FromSeconds(6)).ShouldBeEmpty();
        _navigator.Update(Down, TimeSpan.FromSeconds(7)).ShouldBe([NavInput.Down]);
    }

    [Fact]
    public void A_controller_gone_mad_within_a_stop_does_not_pile_up_without_end()
    {
        var shaking = Enumerable.Range(1, 200).Select(i => (i * 4, i % 2 == 0 ? None : Down)).ToArray();

        int steps = Play([0, 900], shaking)[1].Length;

        steps.ShouldBeInRange(2, BackgroundGamepadSampler.MaxPresses);
    }
}

using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.Application.Tests.Controller;

/// <summary>The controller reading on a thread of its own (ROADMAP Q5b): what each reading keeps, what a
/// frame takes, and that the thread starts and stops. The logic runs through <c>Pump</c>, without a thread.</summary>
public class BackgroundGamepadSamplerTests
{
    private static readonly TimeSpan _patience = TimeSpan.FromSeconds(5);

    private readonly ScriptedGamepadReader _reader = new();

    private static TimeSpan At(int ms) => TimeSpan.FromMilliseconds(ms);

    private static void WaitUntil(Func<bool> condition)
    {
        SpinWait.SpinUntil(condition, _patience).ShouldBeTrue("the condition was not met in time");
    }

    [Fact]
    public void A_reading_publishes_what_is_held_and_whether_a_controller_answered()
    {
        using var sampler = new BackgroundGamepadSampler(_reader);
        _reader.Connect(0, GamepadButtons.A);

        sampler.Pump(At(0));

        sampler.Current.ShouldBe(GamepadButtons.A);
        sampler.AnyConnected.ShouldBeTrue();
    }

    [Fact]
    public void A_tap_shorter_than_a_frame_is_still_taken_once()
    {
        using var sampler = new BackgroundGamepadSampler(_reader);
        _reader.Connect(0, GamepadButtons.B);
        sampler.Pump(At(0));
        _reader.Connect(0, GamepadButtons.None);
        sampler.Pump(At(4));

        sampler.Current.ShouldBe(GamepadButtons.None);
        sampler.Take().ShouldBe(GamepadButtons.B);
        sampler.Take().ShouldBe(GamepadButtons.None);
    }

    [Fact]
    public void A_button_still_held_is_taken_on_every_frame()
    {
        using var sampler = new BackgroundGamepadSampler(_reader);
        _reader.Connect(0, GamepadButtons.DPadDown);
        sampler.Pump(At(0));

        sampler.Take().ShouldBe(GamepadButtons.DPadDown);
        sampler.Pump(At(4));
        sampler.Take().ShouldBe(GamepadButtons.DPadDown);
    }

    [Fact]
    public void Buttons_of_two_readings_between_frames_are_joined()
    {
        using var sampler = new BackgroundGamepadSampler(_reader);
        _reader.Connect(0, GamepadButtons.A);
        sampler.Pump(At(0));
        _reader.Connect(0, GamepadButtons.X);
        sampler.Pump(At(4));

        sampler.Take().ShouldBe(GamepadButtons.A | GamepadButtons.X);
    }

    [Fact]
    public void A_button_let_go_and_pressed_again_between_frames_is_told_as_gone_down()
    {
        // D-OVERLAY-FECHAR-SEGUNDO-A: the A that opens "Close the game?" and the A that confirms it
        // fell in one slow frame; joined, they looked like one A held, and the second was lost.
        using var sampler = new BackgroundGamepadSampler(_reader);
        _reader.Connect(0, GamepadButtons.A);
        sampler.Pump(At(0));
        sampler.Take(out var first).ShouldBe(GamepadButtons.A);
        first.WentDown.ShouldBe([GamepadButtons.A]);

        _reader.Connect(0, GamepadButtons.None);
        sampler.Pump(At(4));
        _reader.Connect(0, GamepadButtons.A);
        sampler.Pump(At(8));

        sampler.Take(out var again).ShouldBe(GamepadButtons.A);
        again.WentDown.ShouldBe([GamepadButtons.A]);
    }

    [Fact]
    public void A_button_only_held_since_the_last_frame_has_not_gone_down()
    {
        using var sampler = new BackgroundGamepadSampler(_reader);
        _reader.Connect(0, GamepadButtons.A);
        sampler.Pump(At(0));
        sampler.Take(out _);

        sampler.Pump(At(4));

        sampler.Take(out var changes).ShouldBe(GamepadButtons.A);
        changes.WentDown.ShouldBeEmpty();
        changes.Held.ShouldBe(GamepadButtons.A);
    }

    [Fact]
    public void Two_taps_of_A_in_one_slow_frame_are_two_presses()
    {
        using var sampler = new BackgroundGamepadSampler(_reader);
        var navigator = new GamepadNavigator();
        navigator.Reset(sampler.Take(out _));

        _reader.Connect(0, GamepadButtons.A);
        sampler.Pump(At(0));
        sampler.Take(out var changes);
        navigator.Update(changes, At(0)).ShouldBe([NavInput.Confirm]);

        _reader.Connect(0, GamepadButtons.None);
        sampler.Pump(At(100));
        _reader.Connect(0, GamepadButtons.A);
        sampler.Pump(At(400));
        sampler.Take(out changes);

        navigator.Update(changes, At(450)).ShouldBe([NavInput.Confirm]);
    }

    [Fact]
    public void A_reading_that_throws_counts_as_nothing_held_and_is_reported_once()
    {
        var errors = new List<Exception>();
        using var sampler = new BackgroundGamepadSampler(_reader, errors.Add);
        _reader.Connect(0, GamepadButtons.A);
        sampler.Pump(At(0));

        _reader.ThrowOnRead = new InvalidOperationException("boom");
        sampler.Pump(At(4));
        sampler.Pump(At(8));

        sampler.Current.ShouldBe(GamepadButtons.None);
        sampler.AnyConnected.ShouldBeFalse();
        errors.Count.ShouldBe(1);
        errors[0].Message.ShouldBe("boom");
    }

    [Fact]
    public void An_error_handler_that_throws_does_not_stop_the_reading()
    {
        using var sampler = new BackgroundGamepadSampler(_reader, _ => throw new InvalidOperationException("log failed"));
        _reader.ThrowOnRead = new InvalidOperationException("boom");

        Should.NotThrow(() => sampler.Pump(At(0)));
    }

    [Fact]
    public void Start_reads_once_before_the_thread_runs()
    {
        using var sampler = new BackgroundGamepadSampler(_reader);
        _reader.Connect(0, GamepadButtons.Y);

        sampler.Start();

        sampler.Take().ShouldBe(GamepadButtons.Y);
    }

    [Fact]
    public void The_thread_follows_the_controller_and_stops_reading_after_Stop()
    {
        using var sampler = new BackgroundGamepadSampler(_reader);
        sampler.Start();
        sampler.Running.ShouldBeTrue();

        _reader.Connect(0, GamepadButtons.RightShoulder);
        WaitUntil(() => sampler.Current == GamepadButtons.RightShoulder);

        sampler.Stop();
        sampler.Running.ShouldBeFalse();
        int reads = _reader.Reads;
        Thread.Sleep(50);
        _reader.Reads.ShouldBe(reads);
    }

    [Fact]
    public void Starting_twice_keeps_one_thread_and_it_can_start_again_after_Stop()
    {
        using var sampler = new BackgroundGamepadSampler(_reader);
        sampler.Start();
        sampler.Start();
        sampler.Stop();
        sampler.Stop();

        sampler.Start();
        _reader.Connect(0, GamepadButtons.Back);

        WaitUntil(() => sampler.Current == GamepadButtons.Back);
    }
}

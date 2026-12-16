using Shouldly;
using Xunit;

namespace SunshineHelper.PlayniteBridge.Tests;

/// <summary>D-OVERLAY-PLAYNITE-ENTRADA, adendo 3 do ADR 0035: Playnite acts on the press of LS and of RS, so the
/// overlay's combo (LS + RS) opened its filter panels before the overlay existed. The gate holds each press back for a
/// short window: both inside it is the combo and Playnite never sees them; one alone is replayed, as it was.</summary>
public sealed class StickComboGateTests
{
    private const int Window = 150;

    private readonly StickComboGate _gate = new(Window);

    [Fact]
    public void A_first_press_is_held_back()
    {
        _gate.Press(StickKey.Left, 0).ShouldBe(GateVerdict.Swallow);
        _gate.HasPending.ShouldBeTrue();
    }

    [Fact]
    public void Both_sticks_inside_the_window_are_the_combo_and_never_reach_playnite()
    {
        _gate.Press(StickKey.Left, 0).ShouldBe(GateVerdict.Swallow);
        _gate.Press(StickKey.Right, 60).ShouldBe(GateVerdict.Swallow);

        _gate.Expire(1_000).ShouldBeEmpty();
        _gate.HasPending.ShouldBeFalse();
        _gate.Release(StickKey.Left).ShouldBe(ReleaseAction.Swallow);
        _gate.Release(StickKey.Right).ShouldBe(ReleaseAction.Swallow);
    }

    [Fact]
    public void The_order_of_the_two_sticks_does_not_matter()
    {
        _gate.Press(StickKey.Right, 0);

        _gate.Press(StickKey.Left, 100).ShouldBe(GateVerdict.Swallow);

        _gate.Expire(1_000).ShouldBeEmpty();
    }

    [Fact]
    public void A_press_alone_is_replayed_when_the_window_ends()
    {
        _gate.Press(StickKey.Left, 0);

        _gate.Expire(Window - 1).ShouldBeEmpty();
        _gate.Expire(Window).ShouldBe([StickKey.Left]);
        _gate.HasPending.ShouldBeFalse();
        _gate.Release(StickKey.Left).ShouldBe(ReleaseAction.Pass);
    }

    [Fact]
    public void A_quick_tap_is_replayed_whole_on_release()
    {
        _gate.Press(StickKey.Right, 0);

        _gate.Release(StickKey.Right).ShouldBe(ReleaseAction.SwallowAndReplayTap);
        _gate.HasPending.ShouldBeFalse();
    }

    [Fact]
    public void The_second_stick_long_after_the_first_is_not_a_combo_and_passes_at_once()
    {
        _gate.Press(StickKey.Left, 0);
        _gate.Expire(Window);

        _gate.Press(StickKey.Right, 2_000).ShouldBe(GateVerdict.Pass);
        _gate.HasPending.ShouldBeFalse();
    }

    [Fact]
    public void A_stick_pressed_again_after_a_full_release_starts_over()
    {
        _gate.Press(StickKey.Left, 0);
        _gate.Press(StickKey.Right, 10);
        _gate.Release(StickKey.Left);
        _gate.Release(StickKey.Right);

        _gate.Press(StickKey.Left, 5_000).ShouldBe(GateVerdict.Swallow);
        _gate.HasPending.ShouldBeTrue();
    }

    [Fact]
    public void Reset_forgets_everything()
    {
        _gate.Press(StickKey.Left, 0);
        _gate.Press(StickKey.Right, 10);

        _gate.Reset();

        _gate.HasPending.ShouldBeFalse();
        _gate.Release(StickKey.Left).ShouldBe(ReleaseAction.Pass);
    }
}

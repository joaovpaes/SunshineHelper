using Shouldly;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Infrastructure.Launcher;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Launcher;

/// <summary>The app's notice to the gate (addendum 12 of ADR 0062), over the real Windows event.</summary>
public sealed class LaunchWaitReleaseTests
{
    private readonly string _name = @"Local\SunshineHelper.Tests." + Guid.NewGuid().ToString("N");

    [Fact]
    public async Task The_notice_wakes_the_gate_once()
    {
        using LaunchWaitRelease gate = LaunchWaitRelease.TryCreate(_name).ShouldNotBeNull();

        LaunchWaitRelease.Signal(_name).ShouldBeTrue();

        (await gate.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken)).ShouldBe(LaunchWaitNotice.Release);
        (await gate.WaitAsync(TimeSpan.Zero, TestContext.Current.CancellationToken)).ShouldBe(LaunchWaitNotice.None);
    }

    [Fact]
    public async Task The_notice_to_leave_last_is_another_one()
    {
        using LaunchWaitRelease gate = LaunchWaitRelease.TryCreate(_name).ShouldNotBeNull();

        LaunchWaitRelease.SignalLeaveLast(_name).ShouldBeTrue();

        (await gate.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken)).ShouldBe(LaunchWaitNotice.LeaveLast);
    }

    // A gate from before CE3 only creates the first event.
    [Fact]
    public void An_older_gate_is_not_asked_to_leave_last()
    {
        using var older = new EventWaitHandle(false, EventResetMode.AutoReset, _name);

        LaunchWaitRelease.SignalLeaveLast(_name).ShouldBeFalse();
    }

    [Fact]
    public void Without_a_gate_listening_the_app_knows_it() => LaunchWaitRelease.Signal(_name).ShouldBeFalse();

    // The other way round (item 7 of addendum CE3 of ADR 0068): Playnite closed by itself.
    [Fact]
    public async Task The_app_hears_each_time_the_gate_says_that_Playnite_closed()
    {
        using LaunchWaitRelease gate = LaunchWaitRelease.TryCreate(_name).ShouldNotBeNull();
        using var heard = new SemaphoreSlim(0);
        using (LaunchWaitRelease.ListenForClosed(() => heard.Release(), _name).ShouldNotBeNull())
        {
            foreach (int _ in Enumerable.Range(0, 2))
            {
                gate.TellClosed().ShouldBeTrue();
                (await heard.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken)).ShouldBeTrue();
            }
        }

        // The pool may hold the event for an instant more (under 1 ms, D-TESTE-PORTEIRO-ESCUTA).
        SpinWait.SpinUntil(() => !gate.TellClosed(), TimeSpan.FromSeconds(5)).ShouldBeTrue("the app stopped listening");
        (await heard.WaitAsync(TimeSpan.FromMilliseconds(100), TestContext.Current.CancellationToken)).ShouldBeFalse();
    }

    [Fact]
    public void Without_the_app_the_gate_knows_it()
    {
        using LaunchWaitRelease gate = LaunchWaitRelease.TryCreate(_name).ShouldNotBeNull();

        gate.TellClosed().ShouldBeFalse();
    }
}

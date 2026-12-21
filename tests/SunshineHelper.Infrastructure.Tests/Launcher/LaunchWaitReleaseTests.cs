using Shouldly;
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

        (await gate.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken)).ShouldBeTrue();
        (await gate.WaitAsync(TimeSpan.Zero, TestContext.Current.CancellationToken)).ShouldBeFalse();
    }

    [Fact]
    public void Without_a_gate_listening_the_app_knows_it() => LaunchWaitRelease.Signal(_name).ShouldBeFalse();
}

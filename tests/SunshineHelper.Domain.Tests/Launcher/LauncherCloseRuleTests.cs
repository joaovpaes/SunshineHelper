using Shouldly;
using SunshineHelper.Domain.Launcher;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Domain.Tests.Launcher;

public sealed class LauncherCloseRuleTests
{
    private static readonly DateTimeOffset _sessionEnd = new(2026, 12, 12, 20, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Schedules_Steam_five_minutes_after_the_session_ends()
    {
        var schedule = LauncherCloseRule.Schedule([CurtainLauncher.Steam], _sessionEnd);

        schedule.Pending.ShouldBe([new PendingLauncherClose(CurtainLauncher.Steam, _sessionEnd.AddMinutes(5))]);
        schedule.LeftOpen.ShouldBeEmpty();
    }

    [Fact]
    public void Leaves_open_a_launcher_without_a_graceful_exit()
    {
        var schedule = LauncherCloseRule.Schedule([CurtainLauncher.Steam, CurtainLauncher.Ea], _sessionEnd);

        schedule.Pending.Select(close => close.Launcher).ShouldBe([CurtainLauncher.Steam]);
        schedule.LeftOpen.ShouldBe([CurtainLauncher.Ea]);
    }

    [Fact]
    public void Nothing_opened_by_the_app_means_nothing_to_close()
    {
        var schedule = LauncherCloseRule.Schedule([], _sessionEnd);

        schedule.Pending.ShouldBeEmpty();
        schedule.LeftOpen.ShouldBeEmpty();
    }

    [Fact]
    public void Waits_until_the_delay_is_over()
    {
        var close = new PendingLauncherClose(CurtainLauncher.Steam, _sessionEnd.AddMinutes(5));

        LauncherCloseRule.Decide(close, _sessionEnd.AddMinutes(4), sessionActive: false, stillRunning: true)
            .ShouldBe(LauncherCloseDecision.Wait);
    }

    [Fact]
    public void Asks_the_launcher_to_quit_once_the_delay_is_over()
    {
        var close = new PendingLauncherClose(CurtainLauncher.Steam, _sessionEnd.AddMinutes(5));

        LauncherCloseRule.Decide(close, _sessionEnd.AddMinutes(5), sessionActive: false, stillRunning: true)
            .ShouldBe(LauncherCloseDecision.Close);
    }

    [Fact]
    public void A_new_session_takes_the_launcher_over_instead_of_closing_it()
    {
        var close = new PendingLauncherClose(CurtainLauncher.Steam, _sessionEnd.AddMinutes(5));

        LauncherCloseRule.Decide(close, _sessionEnd.AddMinutes(10), sessionActive: true, stillRunning: true)
            .ShouldBe(LauncherCloseDecision.HandOverToSession);
    }

    [Fact]
    public void A_launcher_the_person_already_closed_is_dropped()
    {
        var close = new PendingLauncherClose(CurtainLauncher.Steam, _sessionEnd.AddMinutes(5));

        LauncherCloseRule.Decide(close, _sessionEnd.AddMinutes(1), sessionActive: true, stillRunning: false)
            .ShouldBe(LauncherCloseDecision.Drop);
    }
}

using Shouldly;
using SunshineHelper.Infrastructure.CloseGame;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.CloseGame;

/// <summary>How often the app reads the task's state while it waits for the answer. The task ends
/// in about 100 ms (measured on the author's PC, 2026-12-14); a 200 ms read made the overlay wait
/// 430 to 840 ms over a game run as administrator (ADR 0043: under 150 ms).</summary>
public sealed class ElevatedTaskPollTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    [InlineData(999)]
    public void No_primeiro_segundo_le_a_cada_15_ms(int elapsedMs)
    {
        ElevatedTaskPoll.Next(TimeSpan.FromMilliseconds(elapsedMs)).ShouldBe(TimeSpan.FromMilliseconds(15));
    }

    [Theory]
    [InlineData(1000)]
    [InlineData(5000)]
    public void Depois_do_primeiro_segundo_volta_a_ler_a_cada_200_ms(int elapsedMs)
    {
        ElevatedTaskPoll.Next(TimeSpan.FromMilliseconds(elapsedMs)).ShouldBe(TimeSpan.FromMilliseconds(200));
    }
}

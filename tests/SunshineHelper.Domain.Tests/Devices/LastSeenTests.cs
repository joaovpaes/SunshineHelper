using Shouldly;
using SunshineHelper.Domain.Devices;
using Xunit;

namespace SunshineHelper.Domain.Tests.Devices;

public class LastSeenTests
{
    private static readonly DateTime _now = new(2026, 12, 10, 21, 30, 0);

    [Theory]
    [InlineData(2026, 12, 10, 0, LastSeenAge.Today)]
    [InlineData(2026, 12, 9, 23, LastSeenAge.ThisWeek)]
    [InlineData(2026, 12, 4, 0, LastSeenAge.ThisWeek)]
    [InlineData(2026, 12, 3, 23, LastSeenAge.Older)]
    [InlineData(2026, 12, 11, 8, LastSeenAge.Today)]
    public void A_connection_is_dated_by_calendar_day(int year, int month, int day, int hour, LastSeenAge expected) =>
        LastSeen.AgeOf(new DateTime(year, month, day, hour, 0, 0), _now).ShouldBe(expected);
}

namespace SunshineHelper.Domain.Devices;

/// <summary>How the Devices screen words a last connection: the time for today, the weekday
/// for the six days before it, the date for anything older.</summary>
public enum LastSeenAge
{
    Today,
    ThisWeek,
    Older,
}

public static class LastSeen
{
    private const int DaysInAWeek = 7;

    /// <summary>Both values are local time. A moment in the future (the clock was changed) counts as today.</summary>
    public static LastSeenAge AgeOf(DateTime lastSeen, DateTime now) =>
        (now.Date - lastSeen.Date).Days switch
        {
            <= 0 => LastSeenAge.Today,
            < DaysInAWeek => LastSeenAge.ThisWeek,
            _ => LastSeenAge.Older,
        };
}

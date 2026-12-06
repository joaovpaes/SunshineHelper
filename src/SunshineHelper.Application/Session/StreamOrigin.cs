namespace SunshineHelper.Application.Session;

/// <summary>Who was streaming and since when, as the snapshot recorded it.</summary>
public sealed record StreamOrigin(string? ClientName, DateTimeOffset StartedAt);

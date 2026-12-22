namespace SunshineHelper.Application.Session;

/// <summary>Who was streaming, since when, and whether it was the app that opens through the gate (Playnite), as the
/// snapshot recorded it.</summary>
public sealed record StreamOrigin(string? ClientName, DateTimeOffset StartedAt, bool GatedApp);

namespace SunshineHelper.Domain.Session;

/// <summary>One running process, identified the only way that survives PID reuse: the PID
/// together with the moment it started. Windows recycles PIDs, so a PID alone could point
/// at an unrelated program by the time the session ends.</summary>
public sealed record ProcessIdentity(int Id, string Name, DateTimeOffset StartedAt);

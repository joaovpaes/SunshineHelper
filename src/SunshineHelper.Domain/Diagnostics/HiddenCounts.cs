namespace SunshineHelper.Domain.Diagnostics;

/// <summary>What <see cref="LogRedactor"/> hid in a text, by kind (ADR 0038, P11).</summary>
public sealed record HiddenCounts(int Ips, int Macs, int Secrets, int Emails, int Users, int Machines, int SteamIds)
{
    public int Total => Ips + Macs + Secrets + Emails + Users + Machines + SteamIds;
}

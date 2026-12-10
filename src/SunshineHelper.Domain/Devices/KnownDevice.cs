using System.Globalization;

namespace SunshineHelper.Domain.Devices;

/// <summary>A device that has connected at least once, as Moonlight names it. Only these
/// few facts are kept: no IP address, no MAC, no Sunshine key (docs/adr/0014).</summary>
public sealed record KnownDevice
{
    public required string Name { get; init; }

    public required DateTimeOffset FirstSeen { get; init; }

    public required DateTimeOffset LastSeen { get; init; }

    public int ConnectionCount { get; init; }

    /// <summary>Name of the profile applied on the last connection; null when no profile
    /// matched, which is exactly the case where the user may want to create one.</summary>
    public string? LastProfileName { get; init; }

    /// <summary>What the device asked for on the last connection; null when it sent nothing.</summary>
    public int? LastWidth { get; init; }

    public int? LastHeight { get; init; }

    public bool? LastHdr { get; init; }

    /// <summary>The line under the name on the Devices screen: <paramref name="when"/>, then the
    /// resolution and HDR or SDR, each only when it is known.</summary>
    public string Details(string when)
    {
        List<string> parts = [when];
        if (LastWidth is > 0 && LastHeight is > 0)
        {
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"{LastWidth}×{LastHeight}"));
        }

        if (LastHdr is { } hdr)
        {
            parts.Add(hdr ? "HDR" : "SDR");
        }

        return string.Join(" · ", parts);
    }
}

/// <summary>The resolution and HDR a client asked for when it connected.</summary>
public readonly record struct DeviceDisplay(int? Width, int? Height, bool? Hdr);

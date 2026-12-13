using System.Globalization;

namespace SunshineHelper.Domain.Settings;

/// <summary>How a resolution is written where there is little room (protótipo, telas 10 to 16).</summary>
public static class ResolutionLabel
{
    public static string ForChip(Resolution resolution)
    {
        ArgumentNullException.ThrowIfNull(resolution);

        return resolution switch
        {
            { Width: 3840, Height: 2160 } => "4K",
            { Width: 1920, Height: 1080 } => "1080p",
            _ => string.Create(CultureInfo.InvariantCulture, $"{resolution.Width}×{resolution.Height}"),
        };
    }
}

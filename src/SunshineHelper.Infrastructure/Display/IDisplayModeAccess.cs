using SunshineHelper.Application.Session;

namespace SunshineHelper.Infrastructure.Display;

/// <summary>A display mode as Windows reports it.</summary>
public readonly record struct DisplayMode(int Width, int Height, int RefreshRateHz);

/// <summary>
/// Reads and sets the primary display's mode. The real one is
/// <see cref="WindowsDisplayModeAccess"/>; tests hand <see cref="PrimaryDisplayModule"/> a fake
/// so the timing between changes can be checked without touching the screen.
/// </summary>
public interface IDisplayModeAccess
{
    /// <exception cref="InvalidOperationException">The mode could not be read.</exception>
    DisplayMode ReadCurrent();

    /// <summary>Sets the mode for this Windows session only and reads it back.</summary>
    ApplyOutcome Change(int width, int height, int refreshRateHz);
}

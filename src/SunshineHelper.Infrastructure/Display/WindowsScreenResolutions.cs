using System.Runtime.InteropServices;
using SunshineHelper.Domain.Settings;
using Windows.Win32;
using Windows.Win32.Graphics.Gdi;

namespace SunshineHelper.Infrastructure.Display;

/// <summary>
/// The resolutions the main screen accepts at the refresh rate it runs now, for the overlay's
/// Adjust screen (docs/adr/0018-trocar-perfil-no-meio-da-sessao.md). Read-only: nothing is
/// changed here. The refresh rate is the one in use because the app never changes it.
/// </summary>
public static class WindowsScreenResolutions
{
    // Modes smaller than this are for old hardware and only crowd the list.
    private const int MinWidth = 800;
    private const int MinHeight = 600;

    // A safety stop: a driver listing thousands of modes must not freeze the overlay.
    private const int MaxModes = 4096;

    /// <summary>The refresh rate of the main screen, or 60 when it cannot be read.</summary>
    public static int RefreshRate() =>
        Query(ENUM_DISPLAY_SETTINGS_MODE.ENUM_CURRENT_SETTINGS) is { dmDisplayFrequency: > 1 } mode ? (int)mode.dmDisplayFrequency : 60;

    /// <summary>Every resolution of the main screen at its current refresh rate, without
    /// repeats. Empty when the modes cannot be read; the overlay then offers only the values it
    /// already knows.</summary>
    public static IReadOnlyList<Resolution> List()
    {
        try
        {
            var current = Query(ENUM_DISPLAY_SETTINGS_MODE.ENUM_CURRENT_SETTINGS);
            if (current is null)
            {
                return [];
            }

            uint frequency = current.Value.dmDisplayFrequency;
            var found = new HashSet<Resolution>();
            for (int index = 0; index < MaxModes; index++)
            {
                var mode = Query((ENUM_DISPLAY_SETTINGS_MODE)index);
                if (mode is null)
                {
                    break;
                }

                if (mode.Value.dmPelsWidth >= MinWidth
                    && mode.Value.dmPelsHeight >= MinHeight
                    && mode.Value.dmDisplayFrequency == frequency)
                {
                    found.Add(new Resolution((int)mode.Value.dmPelsWidth, (int)mode.Value.dmPelsHeight));
                }
            }

            return [.. found];
        }
        catch (Exception ex) when (ex is InvalidOperationException or COMException or DllNotFoundException)
        {
            return [];
        }
    }

    private static DEVMODEW? Query(ENUM_DISPLAY_SETTINGS_MODE modeNumber)
    {
        var mode = new DEVMODEW { dmSize = (ushort)Marshal.SizeOf<DEVMODEW>() };
        return PInvoke.EnumDisplaySettingsEx(null, modeNumber, ref mode, 0) ? mode : null;
    }
}

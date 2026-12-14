using System.Globalization;
using System.Runtime.InteropServices;
using SunshineHelper.Application.Session;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;

namespace SunshineHelper.Infrastructure.Display;

/// <summary>
/// The primary display through <c>EnumDisplaySettingsEx</c> and <c>ChangeDisplaySettingsEx</c>.
/// </summary>
/// <remarks>
/// Every mode change goes through <c>ChangeDisplaySettingsEx</c> with <c>dwFlags</c> left at
/// zero: an in-session change only, never written to the registry as the user's own default.
/// Confirmation of the applied mode comes only from this call to <c>EnumDisplaySettingsEx</c>,
/// right after changing it — never from an external process. Phase 0 found that an external
/// tool's own readback (<c>QRes /S</c>) can report the previous mode even though the change
/// actually took effect (docs/historico/fase0-resultados.md, "Teste rápido do 4K").
/// </remarks>
public sealed class WindowsDisplayModeAccess : IDisplayModeAccess
{
    public static WindowsDisplayModeAccess Instance { get; } = new();

    private WindowsDisplayModeAccess()
    {
    }

    public DisplayMode ReadCurrent()
    {
        var mode = new DEVMODEW { dmSize = (ushort)Marshal.SizeOf<DEVMODEW>() };

        if (!PInvoke.EnumDisplaySettingsEx(
            null,
            ENUM_DISPLAY_SETTINGS_MODE.ENUM_CURRENT_SETTINGS,
            ref mode,
            0))
        {
            throw new InvalidOperationException("Não foi possível ler o modo de vídeo atual (EnumDisplaySettingsEx).");
        }

        return new DisplayMode((int)mode.dmPelsWidth, (int)mode.dmPelsHeight, (int)mode.dmDisplayFrequency);
    }

    public unsafe ApplyOutcome Change(int width, int height, int refreshRateHz)
    {
        var fields = DEVMODE_FIELD_FLAGS.DM_PELSWIDTH | DEVMODE_FIELD_FLAGS.DM_PELSHEIGHT;

        // Both 0 and 1 mean "whatever the driver's default is" rather than a real rate.
        // Asking for one of those literally can only confuse the driver; leaving the
        // field out entirely lets it keep doing what it was already doing, which is the
        // same outcome and is exactly what this app promises about the refresh rate.
        if (refreshRateHz > 1)
        {
            fields |= DEVMODE_FIELD_FLAGS.DM_DISPLAYFREQUENCY;
        }

        var mode = new DEVMODEW
        {
            dmSize = (ushort)Marshal.SizeOf<DEVMODEW>(),
            dmFields = fields,
            dmPelsWidth = (uint)width,
            dmPelsHeight = (uint)height,
            dmDisplayFrequency = (uint)refreshRateHz,
        };

        // The device name and lParam are both null: the primary display, and no extra
        // parameters. lpDevMode is a raw pointer because Win32 allows null there to mean
        // "use the registry settings" — something a managed `ref` cannot express, which
        // is why this method is unsafe.
        var result = PInvoke.ChangeDisplaySettingsEx(
            default,
            &mode,
            HWND.Null,
            (CDS_TYPE)0,
            null);

        if (result != DISP_CHANGE.DISP_CHANGE_SUCCESSFUL)
        {
            var why = result == DISP_CHANGE.DISP_CHANGE_BADMODE ? UserNotice.DisplayUnsupported : UserNotice.DisplayRefused;
            return ApplyOutcome.Failed($"Troca de resolução recusada pelo driver de vídeo ({result}).", Why(why, width, height));
        }

        var confirmed = ReadCurrent();
        if (confirmed.Width != width || confirmed.Height != height)
        {
            return ApplyOutcome.Failed(
                $"O driver relatou sucesso, mas o modo lido de volta é "
                + $"{confirmed.Width}x{confirmed.Height}, não {width}x{height}.",
                Why(UserNotice.DisplayRefused, width, height));
        }

        return ApplyOutcome.Changed();
    }

    private static UserNotice Why(string key, int width, int height) => new(
        key,
        null,
        width.ToString(CultureInfo.InvariantCulture),
        height.ToString(CultureInfo.InvariantCulture));
}

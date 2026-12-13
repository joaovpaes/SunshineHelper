using SunshineHelper.Application.Playnite;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace SunshineHelper.Infrastructure.Playnite;

/// <summary>
/// Posts <c>WM_ACTIVATEAPP</c> to every top-level window of the thread that owns the window: WPF raises
/// <c>Application.Activated</c> from a hidden window of its own, not from the one on screen. Proved on the tablet
/// (AP4, D-PLAYNITE-CONTROLE-SAIDA). The caller only asks while that program already is in front.
/// </summary>
public sealed class WindowsPlayniteActivation : IPlayniteActivation
{
    private const uint ActivateAppMessage = 0x001C;

    public unsafe bool Activate(nint window)
    {
        uint thread = PInvoke.GetWindowThreadProcessId(new HWND(window), null);
        if (thread == 0)
        {
            return false;
        }

        int delivered = 0;
        _ = PInvoke.EnumThreadWindows(
            thread,
            (handle, _) =>
            {
                // Notify, not Send: a Playnite that is busy or hung never holds this app.
                if (PInvoke.SendNotifyMessage(handle, ActivateAppMessage, new WPARAM(1), new LPARAM(0)))
                {
                    delivered++;
                }

                return true;
            },
            new LPARAM(0));
        return delivered > 0;
    }
}

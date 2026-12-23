using SunshineHelper.Application.Playnite;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace SunshineHelper.Infrastructure.Playnite;

/// <summary>
/// Posts <c>WM_ACTIVATEAPP</c> to every top-level window of the thread that owns the window: WPF raises
/// <c>Application.Activated</c> and <c>Deactivated</c> from a hidden window of its own, not from the one on screen.
/// Proved on the tablet (AP4): 1 gives Playnite the controller back (D-PLAYNITE-CONTROLE-SAIDA), 0 makes it ignore the
/// controller (D-OVERLAY-PLAYNITE-ENTRADA).
/// </summary>
public sealed class WindowsPlayniteActivation : IPlayniteActivation
{
    private const uint ActivateAppMessage = 0x001C;

    public unsafe PlaynitePlace Place(nint window)
    {
        uint playnite = 0;
        if (PInvoke.GetWindowThreadProcessId(new HWND(window), &playnite) == 0)
        {
            return PlaynitePlace.Gone;
        }

        uint front = 0; // Stays 0 when no window is in front.
        _ = PInvoke.GetWindowThreadProcessId(PInvoke.GetForegroundWindow(), &front);
        return front == playnite ? PlaynitePlace.InFront : PlaynitePlace.Behind;
    }

    public bool Activate(nint window) => Post(window, active: true);

    public bool Deactivate(nint window) => Post(window, active: false);

    private static unsafe bool Post(nint window, bool active)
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
                if (PInvoke.SendNotifyMessage(handle, ActivateAppMessage, new WPARAM(active ? 1u : 0u), new LPARAM(0)))
                {
                    delivered++;
                }

                return true;
            },
            new LPARAM(0));
        return delivered > 0;
    }
}

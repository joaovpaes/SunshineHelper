using System.Runtime.InteropServices;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Keyboard;
using Windows.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace SunshineHelper.Infrastructure.Overlay;

/// <summary>
/// Sends the keys of a shortcut with <c>SendInput</c> (docs/adr/0015-overlay-pelo-controle.md, PR H).
/// Windows hands the keys to the window in front; one that runs as administrator ignores keys
/// from a program that does not (UIPI), which shows up as fewer events accepted than sent.
/// </summary>
public sealed class WindowsKeyboardSender : IKeyboardSender
{
    public int Send(IReadOnlyList<int> virtualKeys)
    {
        ArgumentNullException.ThrowIfNull(virtualKeys);

        if (virtualKeys.Count == 0)
        {
            return 0;
        }

        var inputs = new INPUT[virtualKeys.Count * 2];
        for (int i = 0; i < virtualKeys.Count; i++)
        {
            inputs[i] = Key(virtualKeys[i], release: false);
            inputs[^(i + 1)] = Key(virtualKeys[i], release: true);
        }

        return (int)PInvoke.SendInput(inputs, Marshal.SizeOf<INPUT>());
    }

    /// <summary>
    /// The physical code (scan code) of a key on the current keyboard layout. Programs that read
    /// the keyboard through DirectInput or raw input, such as RTSS, see only this code; a key sent
    /// without it arrives as code 0 and their shortcut never fires (D-ATALHO-RTSS).
    /// </summary>
    public static ushort ScanCode(int virtualKey) =>
        (ushort)PInvoke.MapVirtualKey((uint)virtualKey, MAP_VIRTUAL_KEY_TYPE.MAPVK_VK_TO_VSC);

    private static INPUT Key(int virtualKey, bool release)
    {
        var flags = default(KEYBD_EVENT_FLAGS);
        if (KeyCatalog.IsExtended(virtualKey))
        {
            flags |= KEYBD_EVENT_FLAGS.KEYEVENTF_EXTENDEDKEY;
        }

        if (release)
        {
            flags |= KEYBD_EVENT_FLAGS.KEYEVENTF_KEYUP;
        }

        return new INPUT
        {
            type = INPUT_TYPE.INPUT_KEYBOARD,
            Anonymous = new INPUT._Anonymous_e__Union
            {
                ki = new KEYBDINPUT { wVk = (VIRTUAL_KEY)virtualKey, wScan = ScanCode(virtualKey), dwFlags = flags },
            },
        };
    }
}

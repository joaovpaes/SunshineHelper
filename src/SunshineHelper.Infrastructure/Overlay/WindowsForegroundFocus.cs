using Windows.Win32;
using Windows.Win32.Foundation;

namespace SunshineHelper.Infrastructure.Overlay;

/// <summary>How a window got the focus, or that it did not.</summary>
public enum FocusOutcome
{
    /// <summary>Windows kept another window in front.</summary>
    Refused,

    /// <summary>The window was already in front.</summary>
    AlreadyInFront,

    /// <summary>Windows accepted the first plain request.</summary>
    Direct,

    /// <summary>Accepted after the app sent a key that no program uses (Windows lets the
    /// program that sent the last input change the focus).</summary>
    AfterInput,

    /// <summary>Accepted after the app joined the input of the window in front for a moment.</summary>
    AttachedInput,
}

/// <summary>
/// The two focus moves of the overlay (docs/adr/0015-overlay-pelo-controle.md, "Janela do
/// overlay"): remember which window is in front, and bring a window to the front. Windows
/// refuses a plain request from a program in the background (the "foreground lock"), so this
/// tries, in order: the plain request; the same after sending a key that no program uses
/// (Windows lets the program that sent the last input move the focus); and joining the input of
/// the window in front for a moment. Each step is checked by reading the window in front again.
/// If all fail the overlay works anyway and the buttons may also reach the game (risk R8).
/// </summary>
public static class WindowsForegroundFocus
{
    /// <summary>A virtual-key code Windows leaves unassigned (0xE8): pressing it changes nothing
    /// in any program, but counts as input from this app.</summary>
    private const int UnassignedKey = 0xE8;

    private static readonly int[] _unlockKey = [UnassignedKey];

    /// <summary>The window in front right now, or 0 when there is none.</summary>
    public static nint GetForeground() => PInvoke.GetForegroundWindow().Value;

    /// <summary>Asks Windows to bring <paramref name="window"/> to the front and says how it went.</summary>
    public static FocusOutcome Focus(nint window)
    {
        if (window == 0)
        {
            return FocusOutcome.Refused;
        }

        var target = new HWND(window);
        if (IsInFront(target))
        {
            return FocusOutcome.AlreadyInFront;
        }

        if (PInvoke.SetForegroundWindow(target) && IsInFront(target))
        {
            return FocusOutcome.Direct;
        }

        _ = new WindowsKeyboardSender().Send(_unlockKey);
        if (PInvoke.SetForegroundWindow(target) && IsInFront(target))
        {
            return FocusOutcome.AfterInput;
        }

        if (WithAttachedInput(target) && IsInFront(target))
        {
            return FocusOutcome.AttachedInput;
        }

        return FocusOutcome.Refused;
    }

    private static bool IsInFront(HWND window) => PInvoke.GetForegroundWindow().Value == window.Value;

    /// <summary>Joins this thread's input to the thread of the window in front, asks for the
    /// focus, and separates them again (always, even if the request fails).</summary>
    private static unsafe bool WithAttachedInput(HWND target)
    {
        HWND front = PInvoke.GetForegroundWindow();
        if (front.Value == 0)
        {
            return PInvoke.SetForegroundWindow(target);
        }

        uint processId = 0;
        uint frontThread = PInvoke.GetWindowThreadProcessId(front, &processId);
        uint ownThread = PInvoke.GetCurrentThreadId();
        if (frontThread == 0 || frontThread == ownThread)
        {
            return PInvoke.SetForegroundWindow(target);
        }

        if (!PInvoke.AttachThreadInput(ownThread, frontThread, true))
        {
            return false;
        }

        try
        {
            _ = PInvoke.BringWindowToTop(target);
            return PInvoke.SetForegroundWindow(target);
        }
        finally
        {
            _ = PInvoke.AttachThreadInput(ownThread, frontThread, false);
        }
    }
}

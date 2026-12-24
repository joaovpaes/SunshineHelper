using SunshineHelper.Application.Overlay;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace SunshineHelper.Infrastructure.Overlay;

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

    /// <summary>How long the last look waits for a switch Windows accepted but had not done yet.</summary>
    private static readonly TimeSpan _lateSwitchWait = TimeSpan.FromMilliseconds(300);

    private static readonly TimeSpan _lateSwitchStep = TimeSpan.FromMilliseconds(50);

    private static readonly int[] _unlockKey = [UnassignedKey];

    /// <summary>The window in front right now, or 0 when there is none.</summary>
    public static nint GetForeground() => PInvoke.GetForegroundWindow().Value;

    /// <summary>The process of the window in front right now, or 0 when there is none.</summary>
    public static unsafe int GetForegroundProcessId()
    {
        HWND front = PInvoke.GetForegroundWindow();
        if (front.Value == 0)
        {
            return 0;
        }

        uint processId = 0;
        _ = PInvoke.GetWindowThreadProcessId(front, &processId);
        return (int)processId;
    }

    /// <summary>Asks Windows to bring <paramref name="window"/> to the front and says how it went. The requests go out at
    /// once, on the caller's thread; the last look, almost all of the time this takes, does not hold that thread (REF4).</summary>
    /// <param name="window">The window to bring.</param>
    /// <param name="log">Told how long each request took, on any thread; null measures nothing.</param>
    public static async Task<FocusOutcome> FocusAsync(nint window, Action<string>? log = null)
    {
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        var steps = new StepTimes(() => System.Diagnostics.Stopwatch.GetElapsedTime(started));
        FocusOutcome outcome = Request(window, steps);
        if (outcome == FocusOutcome.Refused && window != 0)
        {
            outcome = await WaitInFrontAsync(window).ConfigureAwait(false) ? FocusOutcome.Delayed : FocusOutcome.Refused;
            steps.Mark("wait");
        }

        if (outcome != FocusOutcome.AlreadyInFront)
        {
            log?.Invoke(steps.Describe("focus steps"));
        }

        return outcome;
    }

    /// <summary>Sends the unassigned key, so the next request for the front counts as coming from the program of
    /// the last input. With the program in front frozen, Windows was measured to hold this call for ~630 ms
    /// (D-OVERLAY-PRIMEIRA-ABERTURA): send it before the freeze.</summary>
    public static void SendUnlockKey() => _ = new WindowsKeyboardSender().Send(_unlockKey);

    private static FocusOutcome Request(nint window, StepTimes steps)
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

        bool done = PInvoke.SetForegroundWindow(target) && IsInFront(target);
        steps.Mark("first");
        if (done)
        {
            return FocusOutcome.Direct;
        }

        SendUnlockKey();
        steps.Mark("key");
        done = PInvoke.SetForegroundWindow(target) && IsInFront(target);
        steps.Mark("after-key");
        if (done)
        {
            return FocusOutcome.AfterInput;
        }

        done = WithAttachedInput(target) && IsInFront(target);
        steps.Mark("attached");
        return done ? FocusOutcome.AttachedInput : FocusOutcome.Refused;
    }

    private static bool IsInFront(nint window) => PInvoke.GetForegroundWindow().Value == window;

    /// <summary>Looks again for a short moment: a switch Windows accepted can show up only after
    /// the window that was in front answered (seen in the preview.16 test, where the window came
    /// to the front although the first look said no).</summary>
    private static async Task<bool> WaitInFrontAsync(nint window)
    {
        for (var waited = TimeSpan.Zero; waited < _lateSwitchWait; waited += _lateSwitchStep)
        {
            await Task.Delay(_lateSwitchStep).ConfigureAwait(false);
            if (IsInFront(window))
            {
                return true;
            }
        }

        return false;
    }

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

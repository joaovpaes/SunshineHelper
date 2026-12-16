using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Transitions;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Accessibility;
using Windows.Win32.UI.WindowsAndMessaging;

namespace SunshineHelper.Infrastructure.Transitions;

/// <summary>
/// Hears one game window go (hidden or destroyed) through a Windows event hook (D-CORTINA-SAIDA-PELO-JOGO): nothing runs
/// while the window stays, so the cost in a session is zero (P13). Read-only: the hook never changes a window. The hook lives
/// on the thread that creates it, which must be the app's UI thread (the events come through its message loop).
/// </summary>
public sealed class WindowsGameWindowWatch : IGameWindowWatch
{
    private readonly Action<Action> _post;

    /// <param name="post">Runs the callback the way the app runs everything the curtain does (on the UI thread, then
    /// refreshes the curtain's timer).</param>
    public WindowsGameWindowWatch(Action<Action> post)
    {
        ArgumentNullException.ThrowIfNull(post);
        _post = post;
    }

    public IDisposable Watch(ProcessIdentity process, nint window, Action gone)
    {
        ArgumentNullException.ThrowIfNull(process);
        ArgumentNullException.ThrowIfNull(gone);

        var handle = new HWND(window);
        var watch = new Hook();

        // Kept in a field of the result: the hook calls this delegate for as long as it lives.
        watch.Callback = (_, eventId, hwnd, idObject, _, _, _) =>
        {
            if (hwnd == handle && idObject == (int)OBJECT_IDENTIFIER.OBJID_WINDOW
                && eventId is PInvoke.EVENT_OBJECT_DESTROY or PInvoke.EVENT_OBJECT_HIDE)
            {
                _post(gone);
            }
        };

        watch.Handle = PInvoke.SetWinEventHook(
            PInvoke.EVENT_OBJECT_DESTROY,
            PInvoke.EVENT_OBJECT_HIDE,
            HMODULE.Null,
            watch.Callback,
            (uint)process.Id,
            0,
            PInvoke.WINEVENT_OUTOFCONTEXT);
        return watch;
    }

    private sealed class Hook : IDisposable
    {
        public WINEVENTPROC? Callback { get; set; }

        public HWINEVENTHOOK Handle { get; set; }

        public void Dispose()
        {
            if (Handle != default)
            {
                _ = PInvoke.UnhookWinEvent(Handle);
                Handle = default;
            }

            Callback = null;
        }
    }
}

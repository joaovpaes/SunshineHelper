using System.Runtime.InteropServices;

namespace SunshineHelper.Infrastructure.Audio;

/// <summary>
/// Calls back when a new audio session of Playnite appears (new-session event of Windows), so a mute left by a
/// crash is undone as soon as Playnite plays again (docs/adr/0063, item 5). Event only, no loop (P13).
/// </summary>
public sealed class PlayniteAudioSessionWatcher : IDisposable
{
    private const int ERender = 0;
    private const int EMultimedia = 1;

    private readonly Notification _notification;
    private IAudioSessionManager2? _manager;
    private bool _registered;

    public PlayniteAudioSessionWatcher(Action playniteSessionOpened)
    {
        _notification = new Notification(playniteSessionOpened);
    }

    /// <summary>Starts watching the default output device. False when Windows has none (nothing breaks).</summary>
    public bool Start()
    {
        try
        {
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorCoClass();
            try
            {
                if (enumerator.GetDefaultAudioEndpoint(ERender, EMultimedia, out IMMDevice device) != 0)
                {
                    return false;
                }

                try
                {
                    Guid iid = typeof(IAudioSessionManager2).GUID;
                    if (device.Activate(ref iid, 23, IntPtr.Zero, out object managerObject) != 0)
                    {
                        return false;
                    }

                    _manager = (IAudioSessionManager2)managerObject;
                    _registered = _manager.RegisterSessionNotification(_notification) == 0;
                    return _registered;
                }
                finally
                {
                    Marshal.ReleaseComObject(device);
                }
            }
            finally
            {
                Marshal.ReleaseComObject(enumerator);
            }
        }
        catch (COMException)
        {
            return false;
        }
    }

    public void Dispose()
    {
        if (_manager is null)
        {
            return;
        }

        try
        {
            if (_registered)
            {
                _manager.UnregisterSessionNotification(_notification);
            }
        }
        catch (COMException)
        {
            // Closing anyway.
        }

        Marshal.ReleaseComObject(_manager);
        _manager = null;
    }

    [ClassInterface(ClassInterfaceType.None)]
    private sealed class Notification(Action opened) : IAudioSessionNotification
    {
        public int OnSessionCreated(IAudioSessionControl2 newSession)
        {
            if (newSession.GetProcessId(out uint pid) == 0 && WindowsPlayniteMixer.IsPlayniteProcess(pid))
            {
                opened();
            }

            return 0;
        }
    }
}

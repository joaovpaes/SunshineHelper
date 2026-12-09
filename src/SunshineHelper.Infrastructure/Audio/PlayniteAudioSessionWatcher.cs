using System.Runtime.InteropServices;

namespace SunshineHelper.Infrastructure.Audio;

/// <summary>
/// Calls back when a new audio session of Playnite appears (new-session event of Windows), so a mute left by a
/// crash is undone as soon as Playnite plays again (docs/adr/0063, item 5). Event only, no loop (P13).
/// F-10: watches every active output device (Playnite may play on a device that was not the default when the app
/// started, such as the stream's speakers), asks each one for its session list before registering (without it
/// Windows may never send the event) and registers from a multithreaded (MTA) thread, as Core Audio requires.
/// </summary>
public sealed class PlayniteAudioSessionWatcher : IDisposable
{
    private const int ERender = 0;
    private const int StateActive = 1;
    private const int ClsCtxAll = 23;

    private readonly Notification _notification;
    private readonly List<Registration> _registrations = [];

    public PlayniteAudioSessionWatcher(Action playniteSessionOpened)
    {
        _notification = new Notification(playniteSessionOpened);
    }

    /// <summary>Starts watching every active output device, on a pool (MTA) thread. Returns how many are watched;
    /// 0 when Windows has none or Core Audio refused (nothing breaks).</summary>
    public Task<int> StartAsync() =>
        // The UI thread is STA: there Windows does not send session events. A pool thread is MTA.
        Task.Run(StartOnThisThread);

    private int StartOnThisThread()
    {
        try
        {
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorCoClass();
            try
            {
                if (enumerator.EnumAudioEndpoints(ERender, StateActive, out IMMDeviceCollection devices) != 0)
                {
                    return 0;
                }

                try
                {
                    devices.GetCount(out uint count);
                    for (uint i = 0; i < count; i++)
                    {
                        if (devices.Item(i, out IMMDevice device) != 0)
                        {
                            continue;
                        }

                        try
                        {
                            TryWatch(device);
                        }
                        finally
                        {
                            Marshal.ReleaseComObject(device);
                        }
                    }
                }
                finally
                {
                    Marshal.ReleaseComObject(devices);
                }
            }
            finally
            {
                Marshal.ReleaseComObject(enumerator);
            }
        }
        catch (COMException)
        {
            // Whatever was registered keeps working.
        }

        return _registrations.Count;
    }

    private void TryWatch(IMMDevice device)
    {
        Guid iid = typeof(IAudioSessionManager2).GUID;
        if (device.Activate(ref iid, ClsCtxAll, IntPtr.Zero, out object managerObject) != 0)
        {
            return;
        }

        var manager = (IAudioSessionManager2)managerObject;
        try
        {
            // Asked before registering and kept while watching (documented need for the new-session event).
            if (manager.GetSessionEnumerator(out IAudioSessionEnumerator sessions) != 0)
            {
                Marshal.ReleaseComObject(manager);
                return;
            }

            if (manager.RegisterSessionNotification(_notification) != 0)
            {
                Release(sessions, manager);
                return;
            }

            _registrations.Add(new Registration(manager, sessions));
        }
        catch (COMException)
        {
            Marshal.ReleaseComObject(manager);
            throw;
        }
    }

    public void Dispose()
    {
        foreach (var registration in _registrations)
        {
            try
            {
                registration.Manager.UnregisterSessionNotification(_notification);
            }
            catch (COMException)
            {
                // Closing anyway.
            }

            Release(registration.Sessions, registration.Manager);
        }

        _registrations.Clear();
    }

    private static void Release(IAudioSessionEnumerator sessions, IAudioSessionManager2 manager)
    {
        Marshal.ReleaseComObject(sessions);
        Marshal.ReleaseComObject(manager);
    }

    private sealed record Registration(IAudioSessionManager2 Manager, IAudioSessionEnumerator Sessions);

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

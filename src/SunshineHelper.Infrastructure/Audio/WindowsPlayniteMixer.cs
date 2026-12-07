using System.Diagnostics;
using System.Runtime.InteropServices;
using SunshineHelper.Application.Audio;

namespace SunshineHelper.Infrastructure.Audio;

/// <summary>
/// The Windows mixer seen through Playnite's own audio sessions only (docs/adr/0063): sets or reads the
/// mute of the sessions whose process is <c>Playnite.FullscreenApp</c> or <c>Playnite.DesktopApp</c>. Never
/// touches volume, the system audio or any other program. Needs no elevation (P4).
/// </summary>
public sealed class WindowsPlayniteMixer : IPlayniteMixer
{
    private const int ERender = 0;
    private const int StateActive = 1;
    private static readonly string[] _playniteProcesses = ["Playnite.FullscreenApp", "Playnite.DesktopApp"];

    public PlayniteMixerState Read()
    {
        bool any = false;
        bool allMuted = true;
        ForEachPlayniteSession(volume =>
        {
            any = true;
            if (volume.GetMute(out bool muted) == 0 && !muted)
            {
                allMuted = false;
            }

            return true;
        });

        return !any ? PlayniteMixerState.NoSession : allMuted ? PlayniteMixerState.Muted : PlayniteMixerState.NotMuted;
    }

    public bool SetMuted(bool muted)
    {
        bool changed = false;
        Guid context = Guid.Empty;
        ForEachPlayniteSession(volume =>
        {
            if (volume.SetMute(muted, ref context) == 0)
            {
                changed = true;
            }

            return true;
        });
        return changed;
    }

    /// <summary>True when the audio session belongs to a Playnite process. Pure name check, testable.</summary>
    internal static bool IsPlayniteProcessName(string? name) =>
        name is not null && _playniteProcesses.Contains(name, StringComparer.OrdinalIgnoreCase);

    internal static bool IsPlayniteProcess(uint processId)
    {
        if (processId == 0)
        {
            return false;
        }

        try
        {
            using Process process = Process.GetProcessById((int)processId);
            return IsPlayniteProcessName(process.ProcessName);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return false; // Gone, or another user's process: ignored.
        }
    }

    private static void ForEachPlayniteSession(Func<ISimpleAudioVolume, bool> action)
    {
        var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorCoClass();
        try
        {
            if (enumerator.EnumAudioEndpoints(ERender, StateActive, out IMMDeviceCollection devices) != 0)
            {
                return;
            }

            try
            {
                devices.GetCount(out uint deviceCount);
                for (uint d = 0; d < deviceCount; d++)
                {
                    if (devices.Item(d, out IMMDevice device) != 0)
                    {
                        continue;
                    }

                    try
                    {
                        VisitDevice(device, action);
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

    private static void VisitDevice(IMMDevice device, Func<ISimpleAudioVolume, bool> action)
    {
        Guid iid = typeof(IAudioSessionManager2).GUID;
        if (device.Activate(ref iid, 23, IntPtr.Zero, out object managerObject) != 0)
        {
            return;
        }

        var manager = (IAudioSessionManager2)managerObject;
        try
        {
            if (manager.GetSessionEnumerator(out IAudioSessionEnumerator sessions) != 0)
            {
                return;
            }

            try
            {
                sessions.GetCount(out int count);
                for (int i = 0; i < count; i++)
                {
                    if (sessions.GetSession(i, out IAudioSessionControl2 control) != 0)
                    {
                        continue;
                    }

                    try
                    {
                        if (control.GetProcessId(out uint pid) == 0 && IsPlayniteProcess(pid) && control is ISimpleAudioVolume volume)
                        {
                            action(volume);
                        }
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(control);
                    }
                }
            }
            finally
            {
                Marshal.ReleaseComObject(sessions);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(manager);
        }
    }
}

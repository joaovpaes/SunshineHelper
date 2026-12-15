using SunshineHelper.Application.Overlay;

namespace SunshineHelper.Infrastructure.Fps;

/// <summary>
/// Reads and changes RTSS's "show the statistics" flag through <c>RTSSHooks64.dll</c>, the same call RTSS's own
/// hotkeys make (I32). Only while RTSS runs: the flag lives in its shared memory, so with RTSS closed there is nothing to
/// read. Needs no administrator and writes no file; RTSS itself is never started here.
/// </summary>
public sealed class RtssOsd : IRtssOsd
{
    public bool? Read()
    {
        if (!Ready())
        {
            return null;
        }

        try
        {
            return (RtssHooks.GetFlags() & RtssHooks.OsdVisibleFlag) != 0;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            return null; // A test RTSS folder, or an RTSS too old for these calls.
        }
    }

    public bool? Change(bool visible)
    {
        if (!Ready())
        {
            return null;
        }

        try
        {
            // The flags RTSS keeps after the change: what it says now, not what was asked.
            uint flags = RtssHooks.SetFlags(~RtssHooks.OsdVisibleFlag, visible ? RtssHooks.OsdVisibleFlag : 0);
            return (flags & RtssHooks.OsdVisibleFlag) != 0;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            return null;
        }
    }

    private static bool Ready()
    {
        if (!RtssStartTask.IsRunning() || RtssInstallLocator.FindInstallDirectory() is not { } directory)
        {
            return false;
        }

        RtssHooks.EnsureResolver(directory);
        return true;
    }
}

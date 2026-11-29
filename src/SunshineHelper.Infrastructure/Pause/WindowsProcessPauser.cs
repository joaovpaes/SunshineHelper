using System.Runtime.InteropServices;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;

namespace SunshineHelper.Infrastructure.Pause;

/// <summary>
/// Freezes and unfreezes every thread of one process with <c>NtSuspendProcess</c> and
/// <c>NtResumeProcess</c> (docs/adr/0019-pausar-o-jogo-e-combos-menos-intrusivos.md). Both are
/// in ntdll and not in the official documentation, but have existed since Windows XP and are
/// what Resource Monitor's "Suspend process" uses; unlike freezing thread by thread, they do not
/// miss threads created in the meantime. Freezing is counted by Windows, so every suspend here
/// is paired with exactly one resume by <see cref="GamePauseService"/>.
/// </summary>
/// <remarks>The process is opened first and then checked against the expected start time: while
/// the handle is open the PID cannot be given to another process, so the check and the action
/// are about the same process. A program running as administrator refuses the handle
/// (<see cref="ProcessPauseResult.Denied"/>).</remarks>
public sealed partial class WindowsProcessPauser : IProcessPauser
{
    private const uint ProcessSuspendResume = 0x0800;
    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const int ErrorAccessDenied = 5;
    private const int ErrorInvalidParameter = 87;
    private const uint StillActive = 259;
    private const int StatusAccessDenied = unchecked((int)0xC0000022);

    /// <summary>Same slack the launcher module allows between two readings of a start time.</summary>
    private static readonly TimeSpan _startTimeTolerance = TimeSpan.FromSeconds(1);

    public ProcessPauseResult Freeze(ProcessIdentity process) => Run(process, suspend: true);

    public ProcessPauseResult Unfreeze(ProcessIdentity process) => Run(process, suspend: false);

    private static ProcessPauseResult Run(ProcessIdentity process, bool suspend)
    {
        ArgumentNullException.ThrowIfNull(process);

        if (process.Id <= 0)
        {
            return ProcessPauseResult.Gone;
        }

        nint handle = OpenProcess(ProcessSuspendResume | ProcessQueryLimitedInformation, inheritHandle: false, (uint)process.Id);
        if (handle == 0)
        {
            return Marshal.GetLastPInvokeError() switch
            {
                ErrorInvalidParameter => ProcessPauseResult.Gone,
                ErrorAccessDenied => ProcessPauseResult.Denied,
                _ => ProcessPauseResult.Failed,
            };
        }

        try
        {
            if (!GetProcessTimes(handle, out long creation, out _, out _, out _))
            {
                return ProcessPauseResult.Failed;
            }

            if ((DateTimeOffset.FromFileTime(creation) - process.StartedAt).Duration() > _startTimeTolerance)
            {
                // The PID now belongs to another process.
                return ProcessPauseResult.Gone;
            }

            if (!GetExitCodeProcess(handle, out uint exitCode) || exitCode != StillActive)
            {
                return ProcessPauseResult.Gone;
            }

            int status = suspend ? NtSuspendProcess(handle) : NtResumeProcess(handle);
            if (status >= 0)
            {
                return ProcessPauseResult.Done;
            }

            return status == StatusAccessDenied ? ProcessPauseResult.Denied : ProcessPauseResult.Failed;
        }
        finally
        {
            _ = CloseHandle(handle);
        }
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial nint OpenProcess(uint desiredAccess, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, uint processId);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetProcessTimes(nint process, out long creationTime, out long exitTime, out long kernelTime, out long userTime);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetExitCodeProcess(nint process, out uint exitCode);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);

    [LibraryImport("ntdll.dll")]
    private static partial int NtSuspendProcess(nint process);

    [LibraryImport("ntdll.dll")]
    private static partial int NtResumeProcess(nint process);
}

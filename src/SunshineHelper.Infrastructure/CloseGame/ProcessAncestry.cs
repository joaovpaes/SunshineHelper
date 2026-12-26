using System.Globalization;
using System.Runtime.InteropServices;

namespace SunshineHelper.Infrastructure.CloseGame;

/// <summary>
/// The family of a process as one line for the log, from the process up to <c>sunshine</c> or to where
/// it breaks: <c>bravo 1234 &lt;- Playnite.FullscreenApp 900 &lt;- sunshine 77</c>, or
/// <c>bravo 1234 &lt;- 5678 (gone)</c>. It is what the scheduled task checks before it pauses or
/// closes a game that runs as administrator (docs/adr/0017-fechar-jogo-de-administrador.md); when the
/// task says "not started by Sunshine", this line shows why. Like the task (section 9), it goes on past a
/// parent that ended while Windows still tells who started it: <c>900 (ended)</c>. Only names and ids,
/// never window titles.
/// </summary>
public static partial class ProcessAncestry
{
    private const uint QueryLimitedInformation = 0x1000;
    private const int ProcessBasicInformation = 0;

    /// <summary>STATUS_PENDING: what Windows answers as the exit code of a process that still runs.</summary>
    private const int StillRunning = 0x103;
    private const int MaxDepth = 12;

    /// <summary>The line for <paramref name="processId"/>; null when the process list cannot be read.</summary>
    public static string? Describe(int processId)
    {
        try
        {
            return Describe(processId, ProcessTree.ReadAll(), StartOf, EndedParentOf);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Only for the log: a failure here must never change what the caller does.
            return null;
        }
    }

    /// <summary>The walk itself, over a list read beforehand and the ways to read start times and who started a
    /// process that ended.</summary>
    public static string? Describe(
        int processId,
        IReadOnlyDictionary<int, (int ParentId, string Name)> all,
        Func<int, long?> startOf,
        Func<int, int?>? endedParentOf = null)
    {
        if (!all.TryGetValue(processId, out var self))
        {
            return null;
        }

        var parts = new List<string> { Label(self.Name, processId) };
        int current = processId;
        int parentId = self.ParentId;
        long? childStart = startOf(processId);
        for (int depth = 0; depth < MaxDepth; depth++)
        {
            if (parentId <= 0 || parentId == current)
            {
                parts.Add("no parent");
                break;
            }

            string label;
            if (all.TryGetValue(parentId, out var parent))
            {
                label = Label(parent.Name, parentId);
            }
            else if (endedParentOf?.Invoke(parentId) is { } grandparentId)
            {
                parent = (grandparentId, string.Empty);
                label = Id(parentId) + " (ended)";
            }
            else
            {
                parts.Add(Id(parentId) + " (gone)");
                break;
            }

            long? parentStart = startOf(parentId);
            if (parentStart is { } p && childStart is { } c && p >= c)
            {
                // Windows keeps a dead parent's id, and a newer process may hold it now.
                parts.Add(label + " (started after its child: not the real parent)");
                break;
            }

            parts.Add(label);
            if (string.Equals(parent.Name, "sunshine", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            current = parentId;
            parentId = parent.ParentId;
            childStart = parentStart;
        }

        return "ancestry: " + string.Join(" <- ", parts);
    }

    /// <summary>Who started a process that already ended, which Windows tells only while some program keeps it
    /// open (the launch-wait gate does it for Playnite). Null when it still runs, is gone or cannot be read.</summary>
    public static int? EndedParentOf(int processId)
    {
        nint handle = OpenProcess(QueryLimitedInformation, false, (uint)processId);
        if (handle == 0)
        {
            return null;
        }

        try
        {
            return NtQueryInformationProcess(handle, ProcessBasicInformation, out ProcessBasics basics, (uint)Marshal.SizeOf<ProcessBasics>(), 0) >= 0
                && basics.ExitStatus != StillRunning
                    ? (int)basics.ParentProcessId
                    : null;
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    private static string Label(string name, int id) => name + " " + Id(id);

    private static string Id(int id) => id.ToString(CultureInfo.InvariantCulture);

    /// <summary>When the process started (FILETIME), or null when Windows does not say.</summary>
    private static long? StartOf(int processId)
    {
        nint handle = OpenProcess(QueryLimitedInformation, false, (uint)processId);
        if (handle == 0)
        {
            return null;
        }

        try
        {
            return GetProcessTimes(handle, out long created, out _, out _, out _) ? created : null;
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    [LibraryImport("kernel32.dll")]
    private static partial nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint processId);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetProcessTimes(nint process, out long created, out long exited, out long kernel, out long user);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);

    [LibraryImport("ntdll.dll")]
    private static partial int NtQueryInformationProcess(nint process, int informationClass, out ProcessBasics information, uint length, nint returnedLength);

    /// <summary>PROCESS_BASIC_INFORMATION. Only the exit status and the parent are read; the rest keeps the layout right.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private readonly struct ProcessBasics
    {
        public readonly int ExitStatus;
        private readonly nint _environmentBlock;
        private readonly nuint _affinityMask;
        private readonly int _basePriority;
        private readonly nuint _processId;
        public readonly nuint ParentProcessId;
    }
}

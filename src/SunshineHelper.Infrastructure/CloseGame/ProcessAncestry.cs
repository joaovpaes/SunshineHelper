using System.Globalization;
using System.Runtime.InteropServices;

namespace SunshineHelper.Infrastructure.CloseGame;

/// <summary>
/// The family of a process as one line for the log, from the process up to <c>sunshine</c> or to where
/// it breaks: <c>wonder 1234 &lt;- Playnite.FullscreenApp 900 &lt;- sunshine 77</c>, or
/// <c>wonder 1234 &lt;- 5678 (gone)</c>. It is what the scheduled task checks before it pauses or
/// closes a game that runs as administrator (docs/adr/0017-fechar-jogo-de-administrador.md); when the
/// task says "not started by Sunshine", this line shows why. Only names and ids, never window titles.
/// </summary>
public static partial class ProcessAncestry
{
    private const uint QueryLimitedInformation = 0x1000;
    private const int MaxDepth = 12;

    /// <summary>The line for <paramref name="processId"/>; null when the process list cannot be read.</summary>
    public static string? Describe(int processId)
    {
        try
        {
            return Describe(processId, ProcessTree.ReadAll(), StartOf);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Only for the log: a failure here must never change what the caller does.
            return null;
        }
    }

    /// <summary>The walk itself, over a list read beforehand and a way to read start times.</summary>
    public static string? Describe(
        int processId,
        IReadOnlyDictionary<int, (int ParentId, string Name)> all,
        Func<int, long?> startOf)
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

            if (!all.TryGetValue(parentId, out var parent))
            {
                parts.Add(Id(parentId) + " (gone)");
                break;
            }

            long? parentStart = startOf(parentId);
            if (parentStart is { } p && childStart is { } c && p >= c)
            {
                // Windows keeps a dead parent's id, and a newer process may hold it now.
                parts.Add(Label(parent.Name, parentId) + " (started after its child: not the real parent)");
                break;
            }

            parts.Add(Label(parent.Name, parentId));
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
}

using System.Runtime.InteropServices;
using SunshineHelper.Application.Launcher;

namespace SunshineHelper.Infrastructure.Launcher;

/// <summary>
/// <see cref="IStreamGroupReport"/> over the job object Sunshine puts the gate in (addendum 13 of
/// docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md). The job has no name, so only a program inside it can ask, and Windows
/// answers without administrator, also for the jobs created inside it. Also compiled into SunshineHelper.LaunchWait by link: that
/// program has no Win32 generator, so the one call it needs is declared here.
/// </summary>
public sealed partial class WindowsStreamGroupReport(string path) : IStreamGroupReport
{
    private const int JobObjectBasicProcessIdList = 3;
    private const int ErrorMoreData = 234;

    /// <summary>Two 32-bit counts come before the ids, which are pointer-sized.</summary>
    private const int HeaderSize = 8;

    // No job given: the one this program is in.
    public IReadOnlyList<int>? Others() => Members(0) is { } all ? [.. all.Where(id => id != Environment.ProcessId).Order()] : null;

    /// <summary>The ids of the programs in <paramref name="job"/>; 0 is the job this program is in. Null when Windows does not say.</summary>
    public static IReadOnlyList<int>? Members(nint job)
    {
        for (int room = 256; room <= 65_536; room *= 4)
        {
            nint buffer = Marshal.AllocHGlobal(HeaderSize + (room * nint.Size));
            try
            {
                if (QueryInformationJobObject(job, JobObjectBasicProcessIdList, buffer, (uint)(HeaderSize + (room * nint.Size)), 0))
                {
                    int count = Marshal.ReadInt32(buffer, 4);
                    return [.. Enumerable.Range(0, count).Select(i => (int)Marshal.ReadIntPtr(buffer, HeaderSize + (i * nint.Size)))];
                }

                if (Marshal.GetLastPInvokeError() != ErrorMoreData)
                {
                    return null;
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        return null;
    }

    public bool Write(IReadOnlyList<int> ids)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, StreamGroupFile.Format(ids));
            File.Move(temporary, path, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public void Clear()
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The app deletes an old list before it asks for a new one.
        }
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool QueryInformationJobObject(nint job, int informationClass, nint information, uint length, nint returnedLength);
}

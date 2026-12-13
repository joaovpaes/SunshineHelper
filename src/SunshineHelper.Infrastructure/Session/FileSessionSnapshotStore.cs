using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using SunshineHelper.Application.Session;
using Windows.Win32;
using Windows.Win32.Storage.FileSystem;

namespace SunshineHelper.Infrastructure.Session;

/// <summary>
/// The session snapshot on disk, at
/// <c>%LOCALAPPDATA%\SunshineHelper\state\current-session.json</c> by default.
/// </summary>
/// <remarks>
/// Writes go to a temp file that is flushed all the way to the disk before replacing the
/// real one, so a power cut can never leave a half-written snapshot: the file on disk is
/// always either the previous snapshot or the complete new one. This is the one file in
/// the app where that matters — without it there is no way back to the user's own
/// resolution, HDR and FPS settings (docs/adr/0002-arquitetura-do-nucleo.md, "Snapshot
/// atômico e orquestrador").
/// </remarks>
public sealed class FileSessionSnapshotStore : ISessionSnapshotStore
{
    // Up to ~2 s of waiting for another program to let go: well inside the session budget (P3).
    private const int SwapAttempts = 20;

    // FILE_RENAME_FLAG_REPLACE_IF_EXISTS and FILE_RENAME_FLAG_POSIX_SEMANTICS (winbase.h).
    private const uint FileRenameFlagReplaceIfExists = 0x1;
    private const uint FileRenameFlagPosixSemantics = 0x2;

    // DELETE and SYNCHRONIZE access rights (winnt.h): renaming by handle needs only these.
    private const uint AccessDelete = 0x0001_0000;
    private const uint AccessSynchronize = 0x0010_0000;

    private static readonly TimeSpan _swapRetryDelay = TimeSpan.FromMilliseconds(100);

    private readonly string _path;

    public FileSessionSnapshotStore()
        : this(DefaultPath())
    {
    }

    public FileSessionSnapshotStore(string path)
    {
        _path = path;
    }

    public static string DefaultPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SunshineHelper",
        "state",
        "current-session.json");

    public async Task<string?> ReadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_path))
        {
            return null;
        }

        // Shares write and delete so this read never blocks the File.Replace of a write running
        // at the same time (D-SNAPSHOT-EM-USO): the reader keeps the old content, the writer swaps.
        var stream = new FileStream(
            _path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, bufferSize: 4096, useAsync: true);
        await using (stream.ConfigureAwait(false))
        {
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task WriteAtomicAsync(string content, CancellationToken cancellationToken)
    {
        EnsureDirectory();

        const int bufferSize = 4096;

        string tempPath = $"{_path}.tmp";
        var bytes = Encoding.UTF8.GetBytes(content);

        var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize, useAsync: true);
        await using (stream.ConfigureAwait(false))
        {
            await stream.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
            await stream.FlushAsync(cancellationToken).ConfigureAwait(false);

            // Reaches the physical disk, not just the OS cache: a power cut right after
            // this call must still leave a readable snapshot behind.
            stream.Flush(flushToDisk: true);
        }

        // Another program (antivirus, indexer, a test script) may hold the file for a moment
        // without sharing delete: wait a little instead of failing the whole session.
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                SwapIn(tempPath);
                return;
            }
            catch (IOException) when (attempt < SwapAttempts && File.Exists(tempPath))
            {
                await Task.Delay(_swapRetryDelay, cancellationToken).ConfigureAwait(false);
            }
            catch (IOException)
            {
                // Gave up: the previous snapshot stays as it was; do not leave the temp behind.
                File.Delete(tempPath);
                throw;
            }
        }
    }

    // One rename over the old file with POSIX semantics (FileRenameInfoEx): the path always
    // names a whole snapshot, the old or the new, and readers that share delete do not block
    // it. File.Replace left a gap in which the file seemed gone, so a read at that instant saw
    // "no session" (suspected cause of D-OVERLAY-FECHA-SOZINHO); MoveFileEx refuses while a
    // reader has the file open.
    private unsafe void SwapIn(string tempPath)
    {
        using SafeFileHandle handle = PInvoke.CreateFile(
            tempPath,
            AccessDelete | AccessSynchronize,
            FILE_SHARE_MODE.FILE_SHARE_READ | FILE_SHARE_MODE.FILE_SHARE_WRITE | FILE_SHARE_MODE.FILE_SHARE_DELETE,
            lpSecurityAttributes: null,
            FILE_CREATION_DISPOSITION.OPEN_EXISTING,
            FILE_FLAGS_AND_ATTRIBUTES.FILE_ATTRIBUTE_NORMAL,
            hTemplateFile: null);
        if (handle.IsInvalid)
        {
            throw LastError();
        }

        string destination = Path.GetFullPath(_path);
        int nameBytes = destination.Length * sizeof(char);

        // The struct already holds one char, which leaves room for the closing zero.
        int size = sizeof(FILE_RENAME_INFO) + nameBytes;
        var info = (FILE_RENAME_INFO*)NativeMemory.AllocZeroed((nuint)size);
        try
        {
            info->Anonymous.Flags = FileRenameFlagReplaceIfExists | FileRenameFlagPosixSemantics;
            info->FileNameLength = (uint)nameBytes;
            destination.AsSpan().CopyTo(info->FileName.AsSpan(destination.Length));

            if (!PInvoke.SetFileInformationByHandle(handle, FILE_INFO_BY_HANDLE_CLASS.FileRenameInfoEx, info, (uint)size))
            {
                throw LastError();
            }
        }
        finally
        {
            NativeMemory.Free(info);
        }
    }

    // Every failure is an IOException, so the caller's wait-and-retry covers "in use" and "denied".
    private static IOException LastError() =>
        new(Marshal.GetLastPInvokeErrorMessage(), Marshal.GetHRForLastWin32Error());

    public Task DeleteAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (File.Exists(_path))
        {
            File.Delete(_path);
        }

        return Task.CompletedTask;
    }

    public bool Exists() => File.Exists(_path);

    private void EnsureDirectory()
    {
        string? directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}

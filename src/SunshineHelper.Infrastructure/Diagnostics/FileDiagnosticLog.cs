using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Diagnostics;

namespace SunshineHelper.Infrastructure.Diagnostics;

/// <summary>
/// Writes one redacted line per event to <c>%LOCALAPPDATA%\SunshineHelper\logs\app.log</c>
/// (ADR 0044). <see cref="Write"/> only puts the line in a queue and returns: a thread of its
/// own appends whatever has piled up in one go, so the stream never waits for the disk.
/// The active file becomes <c>app-AAAAMMDD.log</c> (then <c>-2</c>, <c>-3</c> on the same day)
/// when the day changes or it passes <see cref="DefaultMaxBytes"/>; archives older than
/// <see cref="DefaultRetentionDays"/> days, or beyond <see cref="DefaultRetentionMaxBytes"/> in
/// total, are deleted. <see cref="Flush"/> and <see cref="Dispose"/> empty the queue (end of the
/// app, a fatal error). Any I/O problem is swallowed: a log that cannot be written must not stop
/// a stream.
/// </summary>
public sealed class FileDiagnosticLog : IDiagnosticLog, IDisposable
{
    public const long DefaultMaxBytes = 10_000_000;
    public const int DefaultRetentionDays = 14;
    public const long DefaultRetentionMaxBytes = 100_000_000;

    private const int QueueCapacity = 10_000;
    private static readonly TimeSpan _batchDelay = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan _drainWait = TimeSpan.FromSeconds(3);

    private readonly string _path;
    private readonly long _maxBytes;
    private readonly TimeProvider _time;
    private readonly int _retentionDays;
    private readonly long _retentionMaxBytes;
    private readonly BlockingCollection<Entry> _queue = new(QueueCapacity);
    private readonly Thread _worker;
    private bool _retentionDone;
    private bool _disposed;

    public FileDiagnosticLog(
        string path,
        long maxBytes = DefaultMaxBytes,
        TimeProvider? time = null,
        int retentionDays = DefaultRetentionDays,
        long retentionMaxBytes = DefaultRetentionMaxBytes)
    {
        _path = Path.GetFullPath(path);
        _maxBytes = maxBytes;
        _time = time ?? TimeProvider.System;
        _retentionDays = retentionDays;
        _retentionMaxBytes = retentionMaxBytes;
        _worker = new Thread(Run) { IsBackground = true, Name = "SunshineHelper.Log" };
        _worker.Start();
    }

    public static string DefaultPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SunshineHelper",
        "logs",
        "app.log");

    /// <summary>Whether the event code goes in the line (the <c>diagnostics.eventIds</c> switch, M19).
    /// Read at each write, so the switch takes effect without restarting. Null: never.</summary>
    public Func<bool>? EventIdsEnabled { get; set; }

    /// <summary>Queues the line and returns at once; a full queue drops the line.</summary>
    public void Write(DiagnosticLevel level, string area, string message) =>
        Write(level, area, DiagnosticEvents.None, message);

    /// <summary>Like the plain write; with the switch on, the line reads <c>area#code: message</c>.</summary>
    public void Write(DiagnosticLevel level, string area, DiagnosticEvent logEvent, string message)
    {
        string tag = logEvent.Id > 0 && EventIdsEnabled?.Invoke() == true
            ? string.Create(CultureInfo.InvariantCulture, $"{area}#{logEvent.Id}")
            : area;
        string line = string.Create(
            CultureInfo.InvariantCulture,
            $"{_time.GetLocalNow():yyyy-MM-dd HH:mm:ss.fff} [{level.ToString().ToUpperInvariant()}] {tag}: {LogRedactor.Redact(message)}")
            .ReplaceLineEndings(" | ");

        Enqueue(new Entry(line, null));
    }

    /// <summary>Waits (a few seconds at most) until everything queued so far is on disk.</summary>
    public void Flush()
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (Enqueue(new Entry(null, done)))
        {
            done.Task.Wait(_drainWait);
        }
    }

    /// <summary>Writes what is queued and stops the thread. Later writes are dropped.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        try
        {
            _queue.CompleteAdding();
        }
        catch (ObjectDisposedException)
        {
            return;
        }

        _worker.Join(_drainWait);
    }

    private bool Enqueue(Entry entry)
    {
        try
        {
            return _queue.TryAdd(entry);
        }
        catch (InvalidOperationException)
        {
            return false; // Completed: the log is closed.
        }
    }

    private void Run()
    {
        var batch = new StringBuilder();
        var waiting = new List<TaskCompletionSource>();
        foreach (Entry first in _queue.GetConsumingEnumerable())
        {
            // A moment for more lines to pile up, so a burst is one write.
            Thread.Sleep(_batchDelay);
            Take(first, batch, waiting);
            while (_queue.TryTake(out Entry next))
            {
                Take(next, batch, waiting);
            }

            if (batch.Length > 0)
            {
                WriteBatch(batch.ToString());
                batch.Clear();
            }

            foreach (TaskCompletionSource done in waiting)
            {
                done.TrySetResult();
            }

            waiting.Clear();
        }
    }

    private static void Take(Entry entry, StringBuilder batch, List<TaskCompletionSource> waiting)
    {
        if (entry.Line is not null)
        {
            batch.AppendLine(entry.Line);
        }
        else if (entry.Done is not null)
        {
            waiting.Add(entry.Done);
        }
    }

    private void WriteBatch(string text)
    {
        try
        {
            string directory = Path.GetDirectoryName(_path)!;
            Directory.CreateDirectory(directory);

            bool rotated = RotateIfNeeded(directory);
            if (rotated || !_retentionDone)
            {
                _retentionDone = true;
                ApplyRetention(directory);
            }

            File.AppendAllText(_path, text, Encoding.UTF8);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Dropped on purpose: see the class remarks.
        }
    }

    private bool RotateIfNeeded(string directory)
    {
        var info = new FileInfo(_path);
        if (!info.Exists)
        {
            return false;
        }

        bool newDay = info.LastWriteTime.Date != _time.GetLocalNow().Date;
        if (!newDay && info.Length < _maxBytes)
        {
            return false;
        }

        string stem = Path.GetFileNameWithoutExtension(_path);
        string extension = Path.GetExtension(_path);
        string day = info.LastWriteTime.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        string archive = Path.Combine(directory, $"{stem}-{day}{extension}");
        for (int n = 2; File.Exists(archive); n++)
        {
            archive = Path.Combine(directory, $"{stem}-{day}-{n.ToString(CultureInfo.InvariantCulture)}{extension}");
        }

        File.Move(_path, archive);
        return true;
    }

    private void ApplyRetention(string directory)
    {
        TryDelete(_path + ".1"); // The single backup of the format before ADR 0044.

        string stem = Path.GetFileNameWithoutExtension(_path);
        string extension = Path.GetExtension(_path);
        DateTime cutoff = _time.GetLocalNow().DateTime.AddDays(-_retentionDays);
        long total = new FileInfo(_path).Exists ? new FileInfo(_path).Length : 0;

        var archives = new DirectoryInfo(directory)
            .EnumerateFiles($"{stem}-*{extension}")
            .OrderByDescending(file => file.LastWriteTime)
            .ToList();
        foreach (FileInfo file in archives)
        {
            total += file.Length;
            if (file.LastWriteTime < cutoff || total > _retentionMaxBytes)
            {
                total -= file.Length;
                TryDelete(file.FullName);
            }
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Still in use or protected: the next rotation tries again.
        }
    }

    private readonly record struct Entry(string? Line, TaskCompletionSource? Done);
}

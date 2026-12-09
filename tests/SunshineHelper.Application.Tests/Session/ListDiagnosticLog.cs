using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.Application.Tests.Session;

/// <summary>Keeps every diagnostic line in memory so a test can read what was written.</summary>
internal sealed class ListDiagnosticLog : IDiagnosticLog
{
    public List<(DiagnosticLevel Level, string Area, string Message)> Entries { get; } = [];

    /// <summary>The event code of each line that carried one (M19), in order.</summary>
    public List<DiagnosticEvent> Events { get; } = [];

    private readonly object _gate = new();
    private readonly List<(DiagnosticLevel Level, string Text, TaskCompletionSource Signal)> _waiters = [];

    public void Write(DiagnosticLevel level, string area, DiagnosticEvent logEvent, string message)
    {
        if (logEvent.Id != 0)
        {
            lock (_gate)
            {
                Events.Add(logEvent);
            }
        }

        Write(level, area, message);
    }

    public void Write(DiagnosticLevel level, string area, string message)
    {
        lock (_gate)
        {
            Entries.Add((level, area, message));
            foreach (var waiter in _waiters.ToArray())
            {
                if (waiter.Level == level && message.Contains(waiter.Text, StringComparison.Ordinal))
                {
                    waiter.Signal.TrySetResult();
                    _waiters.Remove(waiter);
                }
            }
        }
    }

    /// <summary>Completes when a line of this level containing the text has been written
    /// (at once if it already was) — a signal instead of polling with a real delay.</summary>
    public Task WaitForAsync(DiagnosticLevel level, string text)
    {
        lock (_gate)
        {
            if (Entries.Any(entry => entry.Level == level && entry.Message.Contains(text, StringComparison.Ordinal)))
            {
                return Task.CompletedTask;
            }

            var signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _waiters.Add((level, text, signal));
            return signal.Task;
        }
    }

    public bool Contains(DiagnosticLevel level, string text) =>
        Entries.Any(entry => entry.Level == level && entry.Message.Contains(text, StringComparison.Ordinal));
}

using SunshineHelper.Application.Monitoring;

namespace SunshineHelper.Application.Tests.Monitoring;

/// <summary>Says which Sunshine process ids are "running"; counts how often it was asked.</summary>
internal sealed class FakeSunshineProcessProbe : ISunshineProcessProbe
{
    public List<int> Running { get; } = [];

    private readonly object _gate = new();
    private readonly List<(int Count, TaskCompletionSource Signal)> _waiters = [];

    public int Calls { get; private set; }

    /// <summary>Completes once <see cref="FindProcessIds"/> has been called at least
    /// <paramref name="count"/> times — a signal instead of polling with a real delay.</summary>
    public Task WaitForCallsAsync(int count)
    {
        lock (_gate)
        {
            if (Calls >= count)
            {
                return Task.CompletedTask;
            }

            var signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _waiters.Add((count, signal));
            return signal.Task;
        }
    }

    public Exception? Throws { get; set; }

    public IReadOnlyCollection<int> FindProcessIds()
    {
        lock (_gate)
        {
            Calls++;
            foreach (var waiter in _waiters.Where(w => Calls >= w.Count).ToArray())
            {
                waiter.Signal.TrySetResult();
                _waiters.Remove(waiter);
            }
        }

        if (Throws is not null)
        {
            throw Throws;
        }

        return [.. Running];
    }
}

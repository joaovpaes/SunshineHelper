namespace SunshineHelper.Infrastructure.Tests.Monitoring;

/// <summary>
/// A clock whose timers only fire when the test says so (<see cref="Advance"/>), so a
/// polling loop built on <c>Task.Delay(…, timeProvider, …)</c> runs one cycle per call
/// instead of waiting real milliseconds. <see cref="WaitForPendingTimerAsync"/> is the
/// signal "the loop finished this cycle and is sleeping again".
/// </summary>
internal sealed class ManualTimeProvider : TimeProvider
{
    private readonly object _gate = new();
    private readonly List<ManualTimer> _pending = [];
    private readonly List<TaskCompletionSource> _waiters = [];
    private TimeSpan _now = TimeSpan.Zero;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp()
    {
        lock (_gate)
        {
            return _now.Ticks;
        }
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new ManualTimer(this, callback, state);
        timer.Change(dueTime, period);
        return timer;
    }

    /// <summary>Completes once at least one timer is armed and waiting to be advanced.</summary>
    public Task WaitForPendingTimerAsync()
    {
        lock (_gate)
        {
            if (_pending.Count > 0)
            {
                return Task.CompletedTask;
            }

            var signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _waiters.Add(signal);
            return signal.Task;
        }
    }

    /// <summary>Moves the clock forward and fires every timer that comes due.</summary>
    public void Advance(TimeSpan by)
    {
        ManualTimer[] due;
        lock (_gate)
        {
            _now += by;
            due = [.. _pending.Where(timer => timer.DueAt <= _now)];
            foreach (var timer in due)
            {
                _pending.Remove(timer);
            }
        }

        foreach (var timer in due)
        {
            timer.Fire();
        }
    }

    /// <summary>Waits for the loop to be sleeping, then lets exactly that sleep end.</summary>
    public async Task PollOnceAsync(TimeSpan interval)
    {
        await WaitForPendingTimerAsync().ConfigureAwait(false);
        Advance(interval);
    }

    private void Arm(ManualTimer timer, TimeSpan dueTime)
    {
        List<TaskCompletionSource> toSignal;
        lock (_gate)
        {
            _pending.Remove(timer);
            if (dueTime == Timeout.InfiniteTimeSpan)
            {
                return;
            }

            timer.DueAt = _now + dueTime;
            _pending.Add(timer);
            toSignal = [.. _waiters];
            _waiters.Clear();
        }

        foreach (var waiter in toSignal)
        {
            waiter.TrySetResult();
        }
    }

    private void Disarm(ManualTimer timer)
    {
        lock (_gate)
        {
            _pending.Remove(timer);
        }
    }

    private sealed class ManualTimer(ManualTimeProvider owner, TimerCallback callback, object? state) : ITimer
    {
        public TimeSpan DueAt { get; set; }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            owner.Arm(this, dueTime);
            return true;
        }

        public void Fire() => callback(state);

        public void Dispose() => owner.Disarm(this);

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}

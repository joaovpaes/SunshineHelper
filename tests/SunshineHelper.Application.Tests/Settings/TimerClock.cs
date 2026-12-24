namespace SunshineHelper.Application.Tests.Settings;

/// <summary>A clock whose timers fire while it is advanced, on the thread of the test: a wait of 5 minutes ends at once. One that
/// fired can be armed again. An error in what a timer runs goes to the test; in the app it goes to Windows, which ends the
/// app.</summary>
public sealed class TimerClock(DateTimeOffset now) : FakeTimeProvider(now)
{
    private readonly List<Timer> _timers = [];

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        ArgumentNullException.ThrowIfNull(callback);
        var timer = new Timer(this, () => callback(state));
        timer.Change(dueTime, period);
        return timer;
    }

    public void Advance(TimeSpan by)
    {
        DateTimeOffset until = Now + by;
        while (_timers.Where(timer => timer.Due <= until).MinBy(timer => timer.Due) is { } next)
        {
            Now = next.Due;
            _timers.Remove(next);
            next.Fire();
        }

        Now = until;
    }

    private sealed class Timer(TimerClock owner, Action fire) : ITimer
    {
        private bool _disposed;

        public DateTimeOffset Due { get; private set; }

        public void Fire() => fire();

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            if (_disposed)
            {
                return false;
            }

            Due = owner.Now + dueTime;
            owner._timers.Remove(this);
            owner._timers.Add(this);
            return true;
        }

        public void Dispose()
        {
            _disposed = true;
            owner._timers.Remove(this);
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}

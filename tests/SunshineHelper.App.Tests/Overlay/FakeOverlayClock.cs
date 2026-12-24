using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Tests.Settings;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>Time moved by hand. A wait ends only when <see cref="Advance"/> reaches it, and what
/// follows it runs right there, on the test's thread.</summary>
internal sealed class FakeOverlayClock(FakeTimeProvider wall) : IOverlayClock
{
    private readonly DateTimeOffset _start = wall.Now;
    private readonly List<(TimeSpan Due, TaskCompletionSource Done)> _waits = [];

    public TimeSpan Elapsed { get; private set; }

    public DateTimeOffset UtcNow => wall.Now;

    public List<FakeTicker> Tickers { get; } = [];

    public Task Delay(TimeSpan delay)
    {
        var done = new TaskCompletionSource();
        _waits.Add((Elapsed + delay, done));
        return done.Task;
    }

    public IOverlayTicker CreateTicker(TimeSpan interval)
    {
        var ticker = new FakeTicker(interval);
        Tickers.Add(ticker);
        return ticker;
    }

    public void Advance(TimeSpan time)
    {
        TimeSpan target = Elapsed + time;
        while (_waits.Count > 0)
        {
            var next = _waits.MinBy(wait => wait.Due);
            if (next.Due > target)
            {
                break;
            }

            _waits.Remove(next);
            MoveTo(next.Due);
            next.Done.SetResult();
        }

        MoveTo(target);
    }

    private void MoveTo(TimeSpan elapsed)
    {
        Elapsed = elapsed;
        wall.Now = _start + elapsed;
    }
}

internal sealed class FakeTicker(TimeSpan interval) : IOverlayTicker
{
    public event Action? Tick;

    public TimeSpan Interval { get; } = interval;

    public bool Running { get; private set; }

    public void Start() => Running = true;

    public void Stop() => Running = false;

    /// <summary>One tick, as the window's thread would raise it; nothing when stopped.</summary>
    public void Fire()
    {
        if (Running)
        {
            Tick?.Invoke();
        }
    }

    /// <summary>A tick that was already on its way when the timer stopped, as the window's queue may bring one.</summary>
    public void FireLate() => Tick?.Invoke();
}

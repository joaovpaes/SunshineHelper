using System.Windows.Threading;
using SunshineHelper.Application.Overlay;

namespace SunshineHelper.App.Services;

/// <summary>The clock of the overlay in the app: a <see cref="TimeProvider"/> (the system's in the
/// app, ROADMAP Q5c) for the elapsed time and the waits, and a <see cref="DispatcherTimer"/> for
/// the ticks on the window's thread.</summary>
internal sealed class DispatcherOverlayClock(TimeProvider time) : IOverlayClock
{
    private readonly long _start = time.GetTimestamp();

    public TimeSpan Elapsed => time.GetElapsedTime(_start);

    public DateTimeOffset UtcNow => time.GetUtcNow();

    public Task Delay(TimeSpan delay) => Task.Delay(delay, time);

    public IOverlayTicker CreateTicker(TimeSpan interval) => new Ticker(interval);

    private sealed class Ticker : IOverlayTicker
    {
        private readonly DispatcherTimer _timer;

        public Ticker(TimeSpan interval)
        {
            _timer = new DispatcherTimer { Interval = interval };
            _timer.Tick += (_, _) => Tick?.Invoke();
        }

        public event Action? Tick;

        public void Start() => _timer.Start();

        public void Stop() => _timer.Stop();
    }
}

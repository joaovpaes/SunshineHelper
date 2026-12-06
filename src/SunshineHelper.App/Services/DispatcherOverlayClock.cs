using System.Diagnostics;
using System.Windows.Threading;
using SunshineHelper.Application.Overlay;

namespace SunshineHelper.App.Services;

/// <summary>The clock of the overlay in the app: a <see cref="Stopwatch"/>,
/// <see cref="Task.Delay(TimeSpan)"/> and <see cref="DispatcherTimer"/>, as the host used before
/// (ROADMAP PC2a).</summary>
internal sealed class DispatcherOverlayClock : IOverlayClock
{
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    public TimeSpan Elapsed => _clock.Elapsed;

    public Task Delay(TimeSpan delay) => Task.Delay(delay);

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

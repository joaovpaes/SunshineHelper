namespace SunshineHelper.App.Services;

/// <summary>
/// The time of <see cref="OverlayHost"/> (ROADMAP PC2a): a monotonic clock, the waits and the
/// timers that tick on the window's thread. In the app it is <see cref="DispatcherOverlayClock"/>;
/// the characterization tests move time by hand.
/// </summary>
internal interface IOverlayClock
{
    /// <summary>Time since the clock started; only differences matter.</summary>
    TimeSpan Elapsed { get; }

    /// <summary>Waits the given time.</summary>
    Task Delay(TimeSpan delay);

    /// <summary>A timer, stopped, that ticks every <paramref name="interval"/> on the window's thread.</summary>
    IOverlayTicker CreateTicker(TimeSpan interval);
}

/// <summary>A repeating timer.</summary>
internal interface IOverlayTicker
{
    event Action? Tick;

    void Start();

    void Stop();
}

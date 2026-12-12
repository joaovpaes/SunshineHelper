using System.Diagnostics.CodeAnalysis;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// The time of <c>OverlaySession</c> (ROADMAP PC2a): a monotonic clock, the waits and the
/// timers that tick on the window's thread. In the app it is <c>DispatcherOverlayClock</c>;
/// the characterization tests move time by hand.
/// </summary>
public interface IOverlayClock
{
    /// <summary>Time since the clock started; only differences matter.</summary>
    TimeSpan Elapsed { get; }

    /// <summary>The wall clock, to say for how long the stream has been on.</summary>
    DateTimeOffset UtcNow { get; }

    /// <summary>Waits the given time.</summary>
    Task Delay(TimeSpan delay);

    /// <summary>A timer, stopped, that ticks every <paramref name="interval"/> on the window's thread.</summary>
    IOverlayTicker CreateTicker(TimeSpan interval);
}

/// <summary>A repeating timer.</summary>
[SuppressMessage("Naming", "CA1716:Identifiers should not match keywords", Justification = "Start and Stop are the vocabulary of every timer (DispatcherTimer); no other .NET language consumes this interface.")]
public interface IOverlayTicker
{
    event Action? Tick;

    void Start();

    void Stop();
}

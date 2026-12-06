namespace SunshineHelper.Domain.Launcher;

public enum LaunchWaitDecision
{
    KeepWaiting,

    /// <summary>The program ran and no copy of it is left.</summary>
    Closed,

    /// <summary>No copy of the program showed up within <see cref="LaunchWaitRule.AppearTimeout"/>.</summary>
    NeverAppeared,
}

public sealed record LaunchWaitState(bool Appeared, int EmptyReadings)
{
    public static LaunchWaitState Initial { get; } = new(false, 0);
}

public sealed record LaunchWaitStep(LaunchWaitState State, LaunchWaitDecision Decision);

/// <summary>
/// When the launch-wait gate lets go of the stream (docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md):
/// it waits while any copy of the program runs, whoever started it.
/// </summary>
public static class LaunchWaitRule
{
    /// <summary>Two, so that a single reading taken while the program restarts does not end the stream.</summary>
    public const int EmptyReadingsToClose = 2;

    public static TimeSpan AppearTimeout { get; } = TimeSpan.FromSeconds(30);

    public static TimeSpan ReadingInterval { get; } = TimeSpan.FromSeconds(1);

    /// <param name="running">Whether this reading found a copy of the program.</param>
    /// <param name="elapsed">Time since the gate started the program.</param>
    public static LaunchWaitStep Next(LaunchWaitState state, bool running, TimeSpan elapsed)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (running)
        {
            return new(new LaunchWaitState(true, 0), LaunchWaitDecision.KeepWaiting);
        }

        if (!state.Appeared)
        {
            return new(state, elapsed >= AppearTimeout ? LaunchWaitDecision.NeverAppeared : LaunchWaitDecision.KeepWaiting);
        }

        var next = state with { EmptyReadings = state.EmptyReadings + 1 };
        return new(next, next.EmptyReadings >= EmptyReadingsToClose ? LaunchWaitDecision.Closed : LaunchWaitDecision.KeepWaiting);
    }
}

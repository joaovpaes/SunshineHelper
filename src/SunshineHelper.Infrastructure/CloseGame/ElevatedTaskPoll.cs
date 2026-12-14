namespace SunshineHelper.Infrastructure.CloseGame;

/// <summary>
/// How long <see cref="WindowsElevatedGameCloser"/> waits between two reads of the task's state.
/// The auxiliary answers a pause in about 100 ms, and the overlay waits for that answer before it
/// opens over a game run as administrator (ADR 0043: open in under 150 ms). So the first second is
/// read often; after it, the slow answers (a kill waits up to 5 s) are read as before.
/// </summary>
public static class ElevatedTaskPoll
{
    private static readonly TimeSpan _fast = TimeSpan.FromMilliseconds(15);
    private static readonly TimeSpan _slow = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan _fastFor = TimeSpan.FromSeconds(1);

    /// <summary>The wait before the next read, given the time since the task was started.</summary>
    public static TimeSpan Next(TimeSpan sinceStart) => sinceStart < _fastFor ? _fast : _slow;
}

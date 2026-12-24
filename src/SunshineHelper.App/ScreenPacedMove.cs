namespace SunshineHelper.App;

/// <summary>
/// One move drawn at the pace of the screen (D-OVERLAY-FECHAR-TRAVA): waits for each refresh and then takes one step. WPF
/// paces its own animations with a timer of about 16 ms every time it finds that a frame changed nothing on the screen: 64
/// frames per second on a 171 Hz screen.
/// </summary>
/// <param name="length">How long the move takes, from its first step.</param>
/// <param name="step">Draws the move at a share of its time, from 0 to 1. The last one is always 1.</param>
/// <param name="nextFrame">Ends at the next refresh of the screen.</param>
/// <param name="time">The clock that tells how far the move is.</param>
internal sealed class ScreenPacedMove(TimeSpan length, Action<double> step, Func<Task> nextFrame, TimeProvider time)
{
    /// <summary>The longest wait for a refresh: Windows may hold it while the screen changes, and a window on its way out never
    /// stays over the game because of that.</summary>
    private static readonly TimeSpan _longestFrame = TimeSpan.FromMilliseconds(100);

    private bool _stopped;

    /// <summary>No more steps: another move takes over, or the window closed. Called on the window's thread.</summary>
    public void Stop() => _stopped = true;

    /// <summary>Runs the move, with every step where it was called from. True when it got to the end.</summary>
    public async Task<bool> RunAsync()
    {
        long? start = null;
        Task? refresh = null;
        while (true)
        {
            // One wait at a time: a refresh that is late is still the one to wait for.
            refresh ??= nextFrame();
            if (await Task.WhenAny(refresh, Task.Delay(_longestFrame, time)) == refresh)
            {
                await refresh;
                refresh = null;
            }

            if (_stopped)
            {
                return false;
            }

            // From the first step: what the window takes to be ready is not taken from the move.
            start ??= time.GetTimestamp();
            double share = Math.Min(1, time.GetElapsedTime(start.Value) / length);
            step(share);
            if (share >= 1)
            {
                return true;
            }
        }
    }
}

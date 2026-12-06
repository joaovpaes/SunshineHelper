using SunshineHelper.Application.Pause;

namespace SunshineHelper.Application.Controller;

/// <summary>What was in front at one moment after the overlay opened.</summary>
/// <param name="Program">Process name only, never a window title.</param>
/// <param name="IsOverlay">The window in front is the overlay.</param>
/// <param name="Closed">The overlay was already closed at that moment.</param>
public sealed record FrontSample(string Program, bool IsOverlay, bool Closed);

/// <summary>
/// The one log line of each opening of the overlay (ROADMAP Q0): how the request for the focus went,
/// what was in front 100 ms and 300 ms later, and what happened to the pause. It only observes.
/// </summary>
public static class OverlayOpenReport
{
    public static readonly TimeSpan FirstReading = TimeSpan.FromMilliseconds(100);

    public static readonly TimeSpan SecondReading = TimeSpan.FromMilliseconds(300);

    /// <summary>Takes the two readings, waits for the pause and returns the line.</summary>
    /// <param name="focus">How the request for the focus went ("off" when the option is off).</param>
    /// <param name="before">The program in front just before the overlay opened.</param>
    /// <param name="readFront">What is in front right now.</param>
    /// <param name="delay">Waits the given time.</param>
    /// <param name="pause">The pause part of the line; may finish after the readings.</param>
    /// <param name="openMs">Milliseconds from the combo to the overlay drawn (ROADMAP PF2); left out when unknown.</param>
    /// <param name="freeze">With <c>overlay.freezeFirst</c> on: <c>freeze-ms=</c> and <c>freeze-before-show=</c> (Q2b); null keeps the line as it was.</param>
    public static async Task<string> BuildAsync(
        string focus, string before, Func<FrontSample> readFront, Func<TimeSpan, Task> delay, Task<string> pause, int? openMs = null, string? freeze = null)
    {
        ArgumentNullException.ThrowIfNull(readFront);
        ArgumentNullException.ThrowIfNull(delay);
        ArgumentNullException.ThrowIfNull(pause);

        // No ConfigureAwait(false): the readings look at the overlay, which belongs to the caller's thread.
        await delay(FirstReading);
        FrontSample first = readFront();
        await delay(SecondReading - FirstReading);
        FrontSample second = readFront();
        string paused = await pause;

        string gotFront = second.Closed ? "unknown" : second.IsOverlay ? "yes" : "no";
        return $"open report: focus={focus}; before='{before}'; 100ms={Describe(first)}; 300ms={Describe(second)}; got-front={gotFront}; pause={paused}{(openMs is { } ms ? $"; open-ms={ms}" : string.Empty)}{(freeze is null ? string.Empty : "; " + freeze)}";
    }

    /// <summary>The result of the pause and, when there is one, the reason.</summary>
    public static string PauseText(PauseOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);
        string text = outcome.Detail is null ? outcome.Result.ToString() : $"{outcome.Result} ({outcome.Detail})";
        return outcome.Source is null ? text : $"{text}; target={outcome.Source}";
    }

    private static string Describe(FrontSample sample) =>
        sample.Closed ? "closed" : sample.IsOverlay ? "overlay" : $"'{sample.Program}'";
}

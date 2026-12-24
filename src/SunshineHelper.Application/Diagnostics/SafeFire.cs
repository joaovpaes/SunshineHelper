namespace SunshineHelper.Application.Diagnostics;

/// <summary>
/// The one way to start work nobody waits for (M13). A task started with <c>_ = FooAsync()</c>
/// that throws is lost: nobody sees it and the log stays silent. <see cref="Observe"/> keeps
/// the call site as short and writes any failure to the log with a fixed code.
/// </summary>
/// <remarks>
/// It never throws: the catch of every exception is on purpose, because this is the edge
/// where an exception would otherwise vanish (the rule allows <c>catch (Exception)</c> here).
/// Cancellation is a normal end, not an error. The code leads the message until the log gets
/// a field of its own for it, like the crash guard codes.
/// </remarks>
public static class SafeFire
{
    /// <summary>A task nobody waited for failed.</summary>
    public const int FailedCode = 9010;

    // The top of the stack says where it broke. A timer may fail many times, and a whole one would fill the log.
    private const int MaxStackLength = 1000;

    /// <summary>Watches <paramref name="task"/> and logs its failure; returns at once.</summary>
    /// <param name="task">The work already started.</param>
    /// <param name="log">Where a failure is written.</param>
    /// <param name="area">Short source name, such as <c>overlay</c>.</param>
    /// <param name="what">What the task was doing, in a few words.</param>
    public static void Observe(this Task task, IDiagnosticLog log, string area, string what)
    {
        ArgumentNullException.ThrowIfNull(task);
        _ = ObserveAsync(task, log, area, what);
    }

    /// <summary>Same as <see cref="Observe"/>, but lets a caller (or a test) wait for it.</summary>
    public static async Task ObserveAsync(Task task, IDiagnosticLog log, string area, string what)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentNullException.ThrowIfNull(log);

        try
        {
            await task.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // A cancelled background task is how it ends when the session or the app stops.
        }
        catch (Exception ex)
        {
            Tell(ex, log, area, what);
        }
    }

    /// <summary>The same for work that is not a task: what a timer or Windows runs on a thread of its own, where an error ends
    /// the app.</summary>
    public static void Run(Action work, IDiagnosticLog log, string area, string what)
    {
        ArgumentNullException.ThrowIfNull(work);
        ArgumentNullException.ThrowIfNull(log);

        try
        {
            work();
        }
        catch (Exception ex)
        {
            Tell(ex, log, area, what);
        }
    }

    /// <summary>Starts a loop that lasts as long as the app, away from the caller's thread. The loop itself goes on after a bad
    /// round. One that ended by an error all the same would be known only when the app closes and waits for it, and would cut
    /// the closing short: the log tells it at once.</summary>
    public static Task RunLoopAsync(Func<Task> loop, IDiagnosticLog log, string area, string what)
    {
        ArgumentNullException.ThrowIfNull(loop);
        ArgumentNullException.ThrowIfNull(log);

        return ObserveAsync(Task.Run(loop), log, area, what);
    }

    private static void Tell(Exception ex, IDiagnosticLog log, string area, string what)
    {
        try
        {
            log.Write(
                DiagnosticLevel.Error,
                area,
                $"[{FailedCode}] {what} failed in the background: {ex.GetType().Name}: {ex.Message}{Where(ex)}");
        }
        catch (Exception)
        {
            // The log must never take the app down; a line that cannot be written is dropped.
        }
    }

    private static string Where(Exception ex) => ex.StackTrace is not { } stack
        ? string.Empty
        : Environment.NewLine + (stack.Length > MaxStackLength ? stack[..MaxStackLength] + "..." : stack);
}

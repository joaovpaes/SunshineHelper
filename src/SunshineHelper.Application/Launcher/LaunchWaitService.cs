using System.Threading;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Launcher;

namespace SunshineHelper.Application.Launcher;

/// <summary>The program the launch-wait gate opens and watches.</summary>
public interface ILaunchWaitTarget
{
    /// <summary>File name only, for the log (never the full path, which holds the user's name).</summary>
    string Name { get; }

    /// <summary>Whether any copy of it runs in this Windows session, whoever started it.</summary>
    bool IsRunning();

    /// <summary>Starts it. Returns null on success, or why it could not be started.</summary>
    string? Start();
}

/// <summary>
/// The launch-wait gate (docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md): Sunshine runs
/// it as the app's command, so the stream lasts exactly as long as the program does, even when a
/// copy was already open and the new one only handed over to it.
/// </summary>
public sealed class LaunchWaitService(
    ILaunchWaitTarget target,
    IDiagnosticLog log,
    TimeProvider time,
    Func<TimeSpan, CancellationToken, Task> delay)
{
    private const string Area = "launchWait";

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        bool openBefore = target.IsRunning();
        if (target.Start() is { } failure)
        {
            End(DiagnosticLevel.Error, $"failed to start ({failure})");
            return;
        }

        log.Write(DiagnosticLevel.Info, Area, $"started '{target.Name}'; an instance was already open: {(openBefore ? "yes" : "no")}");

        long started = time.GetTimestamp();
        LaunchWaitState state = LaunchWaitState.Initial;
        while (true)
        {
            LaunchWaitStep step = LaunchWaitRule.Next(state, target.IsRunning(), time.GetElapsedTime(started));
            switch (step.Decision)
            {
                case LaunchWaitDecision.Closed:
                    End(DiagnosticLevel.Info, "closed");
                    return;
                case LaunchWaitDecision.NeverAppeared:
                    End(DiagnosticLevel.Warning, "never appeared");
                    return;
            }

            state = step.State;
            await delay(LaunchWaitRule.ReadingInterval, cancellationToken).ConfigureAwait(false);
        }
    }

    private void End(DiagnosticLevel level, string reason) => log.Write(level, Area, $"ending ('{target.Name}'): {reason}");
}

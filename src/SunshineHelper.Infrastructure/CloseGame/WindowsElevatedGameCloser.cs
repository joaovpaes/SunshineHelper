using System.Globalization;
using System.Runtime.InteropServices;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Launcher;

namespace SunshineHelper.Infrastructure.CloseGame;

/// <summary>
/// <see cref="IElevatedGameCloser"/> over the Task Scheduler (docs/adr/0017-fechar-jogo-de-administrador.md,
/// section 2). It starts the task the user allowed on the General screen with <c>RunEx</c>, passing
/// only the operation, the PID and the start time, then reads the task's last result for the log.
/// <c>schtasks /Run</c> cannot pass values to a task, so the Task Scheduler's own COM service is used,
/// late bound (it is a scripting interface, and the app is not trimmed).
/// </summary>
public sealed class WindowsElevatedGameCloser : IElevatedGameCloser
{
    private const int TaskStateRunning = 4;
    private const int TaskStillRunning = 0x00041301;
    private const int TaskNotYetRun = 0x00041303;

    /// <summary>How long the app waits for the task's answer. The auxiliary is quick: a close is
    /// one message, and a kill waits at most 5 s for the game to go.</summary>
    private static readonly TimeSpan _answerTimeout = TimeSpan.FromSeconds(12);

    private static readonly TimeSpan _exitPoll = TimeSpan.FromMilliseconds(250);

    /// <summary>The Task Scheduler keeps the last run time in whole seconds, and a run is told
    /// apart from the one before only by that time: a run started in the same second as the last
    /// one (a pause and its resume, when the overlay is closed quickly) would never be seen as
    /// finished. A new run waits until this long after the last one started.</summary>
    private static readonly TimeSpan _distinctRun = TimeSpan.FromMilliseconds(1100);

    private readonly TimeProvider _time;

    public WindowsElevatedGameCloser(TimeProvider? time = null)
    {
        _time = time ?? TimeProvider.System;
    }

    /// <summary>Reads the task once without running it: the first use of the late binder and of the
    /// Task Scheduler in a process costs tens of milliseconds, paid ahead of the first pause of an
    /// administrator game (D-OVERLAY-PRIMEIRA-ABERTURA). No elevation, nothing changes.</summary>
    public static void WarmUp()
    {
        object? service = ElevatedCloseTaskReader.Connect();
        if (service is null)
        {
            return;
        }

        try
        {
            object? task = ElevatedCloseTaskReader.Find(service);
            if (task is not null)
            {
                _ = ElevatedCloseTaskReader.TargetOf(task);
                Marshal.FinalReleaseComObject(task);
                _ = ReadFinished(service, DateTime.MinValue, out _);
            }
        }
        finally
        {
            Marshal.FinalReleaseComObject(service);
        }
    }

    public Task<ElevatedCloseAttempt> RunAsync(ElevatedCloseOperation operation, ProcessIdentity process, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(process);
        if (operation == ElevatedCloseOperation.SuspendAndFocus)
        {
            throw new ArgumentOutOfRangeException(nameof(operation), operation, "it names two processes");
        }

        return StartAsync(
            process,
            [
            operation switch
            {
                ElevatedCloseOperation.Kill => "kill",
                ElevatedCloseOperation.Suspend => "suspend",
                ElevatedCloseOperation.Resume => "resume",
                ElevatedCloseOperation.Focus => "focus",
                _ => "close",
            },
            process.Id.ToString(CultureInfo.InvariantCulture),
            process.StartedAt.ToFileTime().ToString(CultureInfo.InvariantCulture),
            ],
            cancellationToken);
    }

    public Task<ElevatedCloseAttempt> SuspendAndFocusAsync(ProcessIdentity game, ProcessIdentity app, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(app);

        // The same three values as every other request: game and app go side by side.
        return StartAsync(
            game,
            [
                "suspend-focus",
                string.Create(CultureInfo.InvariantCulture, $"{game.Id}:{app.Id}"),
                string.Create(CultureInfo.InvariantCulture, $"{game.StartedAt.ToFileTime()}:{app.StartedAt.ToFileTime()}"),
            ],
            cancellationToken);
    }

    /// <summary>Starts the task with <paramref name="values"/> and reads its answer;
    /// <paramref name="process"/> is the one acted on, described when it was refused.</summary>
    private async Task<ElevatedCloseAttempt> StartAsync(ProcessIdentity process, string[] values, CancellationToken cancellationToken)
    {
        dynamic? service = null;
        try
        {
            service = ElevatedCloseTaskReader.Connect();
            if (service is null)
            {
                return new ElevatedCloseAttempt(ElevatedCloseStatus.Failed);
            }

            dynamic? task = ElevatedCloseTaskReader.Find((object)service);
            if (task is null)
            {
                return new ElevatedCloseAttempt(ElevatedCloseStatus.NotAllowed);
            }

            // A task left by an older version still points at the old program: never start it
            // (docs/adr/0061-auxiliar-elevado-separado-do-trigger.md, section 2).
            ElevatedCloseTaskTarget target = ElevatedCloseTaskReader.TargetOf((object)task);
            if (target != ElevatedCloseTaskTarget.Current)
            {
                return new ElevatedCloseAttempt(ElevatedCloseStatus.NotAllowed, Detail: "the task needs reinstalling, target " + target);
            }

            DateTime lastRunBefore = (DateTime)task.LastRunTime;
            // LastRunTime is local time, so the local clock of the provider is compared with it.
            TimeSpan sinceLastRun = _time.GetLocalNow().DateTime - lastRunBefore;
            if (sinceLastRun >= TimeSpan.Zero && sinceLastRun < _distinctRun)
            {
                await Task.Delay(_distinctRun - sinceLastRun, _time, cancellationToken).ConfigureAwait(false);
            }

            // Flags 0 and no user: the task runs as registered (the user, elevated).
            task.RunEx(values, 0, 0, string.Empty);

            DateTimeOffset started = _time.GetUtcNow();
            DateTimeOffset deadline = started + _answerTimeout;
            int? finishedOnce = null;
            while (_time.GetUtcNow() < deadline)
            {
                await Task.Delay(ElevatedTaskPoll.Next(_time.GetUtcNow() - started), _time, cancellationToken).ConfigureAwait(false);

                // Read again each time, so the state is the scheduler's, not a cached copy.
                int? finished = ReadFinished((object)service, lastRunBefore, out bool missing);
                if (missing)
                {
                    return new ElevatedCloseAttempt(ElevatedCloseStatus.Unknown);
                }

                // State, last run and last result are three separate reads; a result is taken only
                // when two reads in a row agree, so a value left from the previous run is not.
                if (finished is { } code && finishedOnce == code)
                {
                    // "Not started by Sunshine": say where the family breaks, so the log shows why
                    // (a parent that is gone, a launcher started by hand...). Names and ids only.
                    string? detail = code == (int)ElevatedCloseReason.NotStartedBySunshine
                        ? ProcessAncestry.Describe(process.Id)
                        : null;
                    return new ElevatedCloseAttempt(ElevatedCloseStatus.Finished, code, detail);
                }

                finishedOnce = finished;
            }

            return new ElevatedCloseAttempt(ElevatedCloseStatus.Unknown);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The late binder turns a COM error into the matching .NET exception
            // (FileNotFoundException, UnauthorizedAccessException, COMException...); any of
            // them means the task could not be used, never a crash of the round.
            return new ElevatedCloseAttempt(ElevatedCloseStatus.Failed);
        }
        finally
        {
            if (service is not null)
            {
                Marshal.FinalReleaseComObject((object)service);
            }
        }
    }

    public async Task<bool> WaitForExitAsync(ProcessIdentity process, TimeSpan timeout, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(process);

        DateTimeOffset deadline = _time.GetUtcNow() + timeout;
        while (true)
        {
            if (!SystemProcessList.Contains(SystemProcessList.Read(), process))
            {
                return true;
            }

            if (_time.GetUtcNow() >= deadline)
            {
                return false;
            }

            await Task.Delay(_exitPoll, _time, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>The task's result when it has finished the run started after
    /// <paramref name="lastRunBefore"/>, or null while it has not.</summary>
    private static int? ReadFinished(object service, DateTime lastRunBefore, out bool missing)
    {
        dynamic? current = ElevatedCloseTaskReader.Find(service);
        missing = current is null;
        if (current is null)
        {
            return null;
        }

        try
        {
            int state = (int)current.State;
            DateTime lastRun = (DateTime)current.LastRunTime;
            int result = (int)current.LastTaskResult;
            bool done = state != TaskStateRunning && lastRun != lastRunBefore && result is not (TaskStillRunning or TaskNotYetRun);
            return done ? result : null;
        }
        finally
        {
            Marshal.FinalReleaseComObject((object)current);
        }
    }
}

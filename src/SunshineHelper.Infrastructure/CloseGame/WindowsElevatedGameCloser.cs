using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Protocol;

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
    private const int FileNotFound = unchecked((int)0x80070002);
    private const int PathNotFound = unchecked((int)0x80070003);

    private static readonly TimeSpan _poll = TimeSpan.FromMilliseconds(200);

    /// <summary>How long the app waits for the task's answer. The auxiliary is quick: a close is
    /// one message, and a kill waits at most 5 s for the game to go.</summary>
    private static readonly TimeSpan _answerTimeout = TimeSpan.FromSeconds(12);

    private static readonly TimeSpan _exitPoll = TimeSpan.FromMilliseconds(250);

    /// <summary>The Task Scheduler keeps the last run time in whole seconds, and a run is told
    /// apart from the one before only by that time: a run started in the same second as the last
    /// one (a pause and its resume, when the overlay is closed quickly) would never be seen as
    /// finished. A new run waits until this long after the last one started.</summary>
    private static readonly TimeSpan _distinctRun = TimeSpan.FromMilliseconds(1100);

    public async Task<ElevatedCloseAttempt> RunAsync(ElevatedCloseOperation operation, ProcessIdentity process, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(process);

        string[] values =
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
        ];

        dynamic? service = null;
        try
        {
            service = CreateService();
            if (service is null)
            {
                return new ElevatedCloseAttempt(ElevatedCloseStatus.Failed);
            }

            dynamic? task = GetTask((object)service);
            if (task is null)
            {
                return new ElevatedCloseAttempt(ElevatedCloseStatus.NotAllowed);
            }

            DateTime lastRunBefore = (DateTime)task.LastRunTime;
            TimeSpan sinceLastRun = DateTime.Now - lastRunBefore;
            if (sinceLastRun >= TimeSpan.Zero && sinceLastRun < _distinctRun)
            {
                await Task.Delay(_distinctRun - sinceLastRun, cancellationToken).ConfigureAwait(false);
            }

            // Flags 0 and no user: the task runs as registered (the user, elevated).
            task.RunEx(values, 0, 0, string.Empty);

            DateTimeOffset deadline = DateTimeOffset.UtcNow + _answerTimeout;
            int? finishedOnce = null;
            while (DateTimeOffset.UtcNow < deadline)
            {
                await Task.Delay(_poll, cancellationToken).ConfigureAwait(false);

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

        DateTimeOffset deadline = DateTimeOffset.UtcNow + timeout;
        while (true)
        {
            if (!SystemProcessList.Contains(SystemProcessList.Read(), process))
            {
                return true;
            }

            if (DateTimeOffset.UtcNow >= deadline)
            {
                return false;
            }

            await Task.Delay(_exitPoll, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>The task's result when it has finished the run started after
    /// <paramref name="lastRunBefore"/>, or null while it has not.</summary>
    private static int? ReadFinished(object service, DateTime lastRunBefore, out bool missing)
    {
        dynamic? current = GetTask(service);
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

    private static dynamic? CreateService()
    {
        Type? type = Type.GetTypeFromProgID("Schedule.Service");
        if (type is null)
        {
            return null;
        }

        dynamic? service = Activator.CreateInstance(type);
        service?.Connect();
        return service;
    }

    /// <summary>The registered task, or null when it is not there.</summary>
    private static dynamic? GetTask(object service)
    {
        try
        {
            dynamic folder = ((dynamic)service).GetFolder("\\");
            return folder.GetTask(ElevatedCloseContract.TaskName);
        }
        catch (Exception ex) when (ex.HResult is FileNotFound or PathNotFound)
        {
            // The binder raises FileNotFoundException (or a COMException) for a missing task.
            return null;
        }
    }
}

using System.Globalization;
using System.Threading;

namespace SunshineHelper.Application.Diagnostics;

/// <summary>What the app does after an exception nobody handled on the UI thread.</summary>
public enum CrashAction
{
    /// <summary>Logged and warned about; the app and the session go on.</summary>
    Continue,

    /// <summary>Too many in a row: the process is allowed to go down, and the fatal path
    /// puts the PC back.</summary>
    Fatal,
}

/// <summary>What the fatal path can do for the PC while the process goes down. Implemented
/// by the app host once it is running; before that there is nothing to put back.</summary>
public interface ICrashRecoveryTarget
{
    /// <summary>Lets a frozen game run again (it must never outlive the app frozen).</summary>
    Task ResumePausedGameAsync(CancellationToken cancellationToken);

    /// <summary>Puts the screen back from the session snapshot, through the same queue as
    /// the end of a session.</summary>
    Task RestoreSessionAsync(CancellationToken cancellationToken);
}

/// <summary>
/// The safety net for exceptions nobody handled (M25). It writes each one to the log with a
/// fixed code and, when the process is going down, puts the PC back before it goes (P2).
/// </summary>
/// <remarks>
/// <para>
/// An exception on the UI thread does not end the app: the stream and its session go on,
/// and the end of the session reverts as usual. Three within a minute mean the UI is stuck
/// in a loop, and the process is let go. An unobserved task never ends the app in .NET; it
/// is only logged.
/// </para>
/// <para>
/// The fatal path is best effort within a fixed budget. Whatever it cannot finish, the next
/// start of the app puts back, as it already did before this existed.
/// </para>
/// <para>
/// Codes 9001 to 9006 lead the message until the log gets a field of its own for them.
/// </para>
/// </remarks>
public sealed class CrashGuard
{
    public const string Area = "crash";

    public const int UiExceptionCode = 9001;
    public const int UnobservedTaskCode = 9002;
    public const int FatalCode = 9003;
    public const int StartupFailedCode = 9004;
    public const int RecoveryDoneCode = 9005;
    public const int RecoveryProblemCode = 9006;

    /// <summary>How many UI exceptions within <see cref="UiBurstWindow"/> end the app.</summary>
    public const int UiBurstLimit = 3;

    public static readonly TimeSpan UiBurstWindow = TimeSpan.FromMinutes(1);

    // A whole stack trace is useful, a runaway one is not.
    private const int MaxDetailLength = 4000;

    private readonly IDiagnosticLog _log;
    private readonly TimeProvider _time;
    private readonly TimeSpan _recoveryBudget;
    private readonly Lock _lock = new();
    private readonly Queue<DateTimeOffset> _recentUiExceptions = new();
    private ICrashRecoveryTarget? _target;

    public CrashGuard(IDiagnosticLog log, TimeProvider time, TimeSpan recoveryBudget)
    {
        _log = log;
        _time = time;
        _recoveryBudget = recoveryBudget;
    }

    /// <summary>Set once the host is running; null again while it shuts down.</summary>
    public void SetRecoveryTarget(ICrashRecoveryTarget? target) => Volatile.Write(ref _target, target);

    public CrashAction OnUiException(Exception exception)
    {
        Write(DiagnosticLevel.Error, UiExceptionCode, "unhandled exception on the UI thread", exception);

        lock (_lock)
        {
            DateTimeOffset now = _time.GetUtcNow();
            while (_recentUiExceptions.Count > 0 && now - _recentUiExceptions.Peek() > UiBurstWindow)
            {
                _recentUiExceptions.Dequeue();
            }

            _recentUiExceptions.Enqueue(now);
            return _recentUiExceptions.Count >= UiBurstLimit ? CrashAction.Fatal : CrashAction.Continue;
        }
    }

    public void OnUnobservedTaskException(Exception exception) =>
        Write(DiagnosticLevel.Warning, UnobservedTaskCode, "a background task failed and nobody looked at it", exception);

    public void OnStartupFailed(Exception exception) =>
        Write(DiagnosticLevel.Error, StartupFailedCode, "the app could not start", exception);

    /// <summary>The process is going down: logs why, lets a frozen game run and puts the
    /// screen back, never taking longer than the budget and never throwing.</summary>
    /// <param name="exception">Null when what was thrown is not an <see cref="Exception"/>.</param>
    public async Task OnFatalAsync(Exception? exception)
    {
        Write(DiagnosticLevel.Error, FatalCode, "the app is going down", exception);

        ICrashRecoveryTarget? target = Volatile.Read(ref _target);
        if (target is null)
        {
            Line(DiagnosticLevel.Warning, RecoveryProblemCode, "nothing to put back yet; the next start checks the session snapshot");
            return;
        }

        using var budget = new CancellationTokenSource(_recoveryBudget);
        List<string> problems = [];

        // The game first: a frozen game is worse than a wrong resolution.
        await RunStepAsync("resume the paused game", target.ResumePausedGameAsync, budget, problems).ConfigureAwait(false);
        await RunStepAsync("restore the session", target.RestoreSessionAsync, budget, problems).ConfigureAwait(false);

        if (problems.Count == 0)
        {
            Line(DiagnosticLevel.Info, RecoveryDoneCode, "the PC was put back before the app went down");
        }
        else
        {
            Line(
                DiagnosticLevel.Error,
                RecoveryProblemCode,
                "put back only in part (" + string.Join("; ", problems) + "); the next start checks the session snapshot");
        }
    }

    private static async Task RunStepAsync(
        string name,
        Func<CancellationToken, Task> step,
        CancellationTokenSource budget,
        List<string> problems)
    {
        if (budget.IsCancellationRequested)
        {
            problems.Add(name + ": out of time");
            return;
        }

        try
        {
            // WaitAsync as well as the token: a stuck step may not listen to it.
            await step(budget.Token).WaitAsync(budget.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (budget.IsCancellationRequested)
        {
            problems.Add(name + ": out of time");
        }
        catch (Exception ex)
        {
            // The edge of the app: any failure here is only reported, the next step still runs.
            problems.Add(string.Create(CultureInfo.InvariantCulture, $"{name}: {ex.GetType().Name}: {ex.Message}"));
        }
    }

    private void Write(DiagnosticLevel level, int code, string what, Exception? exception)
    {
        string detail = exception is null ? "(no exception object)" : exception.ToString();
        if (detail.Length > MaxDetailLength)
        {
            detail = detail[..MaxDetailLength] + "...";
        }

        Line(level, code, what + ": " + detail);
    }

    private void Line(DiagnosticLevel level, int code, string message)
    {
        try
        {
            _log.Write(level, Area, string.Create(CultureInfo.InvariantCulture, $"[{code}] {message}"));
        }
        catch (Exception)
        {
            // The log must never be the reason the safety net fails.
        }
    }
}

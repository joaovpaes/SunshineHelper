using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;

namespace SunshineHelper.Application.Controller;

/// <summary>What one request for the front through the administrator task did.</summary>
public enum OverlayFrontResult
{
    /// <summary>The program in front does not run as administrator: the task cannot help, so it
    /// was not started.</summary>
    NotNeeded,

    /// <summary>The permission on the General screen is not there.</summary>
    NotAllowed,

    /// <summary>The overlay is in front.</summary>
    InFront,

    /// <summary>The installed auxiliary is from a version before the <c>focus</c> operation; the
    /// General screen offers to update it.</summary>
    Outdated,

    /// <summary>The task ran and refused, or Windows kept the other window in front.</summary>
    Refused,

    /// <summary>The task was started but its answer did not come in time.</summary>
    NoAnswer,

    /// <summary>The task could not be started, or the app could not read its own process.</summary>
    Failed,
}

/// <summary>
/// Brings the overlay to the front through the administrator task when a game that runs as
/// administrator keeps the app from doing it itself (docs/adr/0017-fechar-jogo-de-administrador.md,
/// section 7). Windows' protection between integrity levels (UIPI) blocks every way the app asks
/// for the front over an elevated window; the task runs elevated and may. Only used after the
/// app's own request failed, and only when the program in front runs as administrator; the task
/// checks on its own that the target is this app and that it has one always-on-top window.
/// </summary>
public sealed class OverlayFrontService
{
    private const string Area = "overlay";

    private readonly IElevatedGameCloser _elevated;
    private readonly Func<ProcessIdentity?> _self;
    private readonly IDiagnosticLog _log;
    private readonly Func<ProcessIdentity, nint, WindowCloseResult>? _probe;

    /// <param name="elevated">The scheduled task.</param>
    /// <param name="self">This app's own process (PID, name and exact start time), or null when it
    /// cannot be read.</param>
    /// <param name="log">Where each outcome is written.</param>
    /// <param name="probe">Sends a harmless message to a window (<see cref="IGameWindowController.ProbeWindow"/>);
    /// <see cref="WindowCloseResult.Denied"/> means the program runs as administrator. Null: not checked.</param>
    public OverlayFrontService(IElevatedGameCloser elevated, Func<ProcessIdentity?> self, IDiagnosticLog log, Func<ProcessIdentity, nint, WindowCloseResult>? probe = null)
    {
        ArgumentNullException.ThrowIfNull(elevated);
        ArgumentNullException.ThrowIfNull(self);
        ArgumentNullException.ThrowIfNull(log);
        _elevated = elevated;
        _self = self;
        _log = log;
        _probe = probe;
    }

    /// <summary>The window in front as the task sees it. A game run as administrator is often
    /// identified like any program (the app may read its start time), so it comes as
    /// <see cref="ForegroundStatus.Found"/>; Windows refusing the app's message to its window tells
    /// it apart, the same check closing a game makes (D-OVERLAY-ABRIR-ADMIN).</summary>
    public ForegroundWindow Classify(ForegroundWindow front)
    {
        ArgumentNullException.ThrowIfNull(front);

        return front is { Status: ForegroundStatus.Found, Process: { } process, Window: not 0 }
            && _probe is { } probe
            && probe(process, front.Window) == WindowCloseResult.Denied
                ? front with { Status = ForegroundStatus.Elevated }
                : front;
    }

    /// <summary>Whether the task can help with <paramref name="front"/> in front: only a program
    /// that runs as administrator blocks the app's own request in a way the task gets around.</summary>
    public static bool NeedsTask(ForegroundWindow? front) => front is { Status: ForegroundStatus.Elevated };

    /// <summary>This app's own process, the target of a request for the front; null when it cannot be read.</summary>
    public ProcessIdentity? Self() => _self();

    /// <summary>Asks the task to bring the overlay over <paramref name="front"/> and logs how it
    /// went. <paramref name="moment"/> says when, for the log ("when it opened").</summary>
    public async Task<OverlayFrontResult> BringForwardAsync(ForegroundWindow front, string moment, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(front);
        ArgumentNullException.ThrowIfNull(moment);

        if (!NeedsTask(front))
        {
            return OverlayFrontResult.NotNeeded;
        }

        string program = front.Process?.Name ?? "a program";
        ProcessIdentity? app = _self();
        if (app is null)
        {
            _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.FrontOwnProcessUnreadable, "could not read this app's own process, so the administrator task was not asked to bring the overlay over '" + program + "' (" + moment + ")");
            return OverlayFrontResult.Failed;
        }

        ElevatedCloseAttempt attempt = await _elevated.RunAsync(ElevatedCloseOperation.Focus, app, cancellationToken).ConfigureAwait(false);
        int code = attempt.ExitCode ?? -1;
        switch (attempt.Status)
        {
            case ElevatedCloseStatus.NotAllowed:
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.FrontNotAllowed, "'" + program + "' runs as administrator and keeps the front (" + moment + "); on the General screen, 'Allow closing administrator games' lets the overlay take it" + attempt.LogSuffix);
                return OverlayFrontResult.NotAllowed;

            case ElevatedCloseStatus.Finished when code == (int)ElevatedCloseReason.Done:
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.FrontTaken, "took the front over '" + program + "' through the administrator task (" + moment + ")");
                return OverlayFrontResult.InFront;

            case ElevatedCloseStatus.Finished when code == (int)ElevatedCloseReason.BadArguments:
                _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.FrontTaskOutdated, "the administrator task is from an older version and cannot bring the overlay to the front; click 'Update' on the General screen");
                return OverlayFrontResult.Outdated;

            case ElevatedCloseStatus.Finished:
                _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.FrontTaskRefused, "the administrator task did not bring the overlay over '" + program + "' (" + moment + "): " + ElevatedCloseReasons.Describe(code, attempt.Detail));
                return OverlayFrontResult.Refused;

            case ElevatedCloseStatus.Unknown:
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.FrontTaskNoAnswer, "the administrator task did not answer in time (" + moment + "); the overlay may still come to the front");
                return OverlayFrontResult.NoAnswer;

            default:
                _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.FrontTaskNotStarted, "the administrator task could not be started to bring the overlay to the front (" + moment + ")");
                return OverlayFrontResult.Failed;
        }
    }
}

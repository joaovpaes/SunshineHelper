using SunshineHelper.Application.Channel;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.DesktopWindows;

/// <summary>How an action of the Windows screen went.</summary>
public enum WindowActionStatus
{
    /// <summary>X: the request to close reached the window; the program decides what to do.</summary>
    Requested,

    /// <summary>Y: the program is gone.</summary>
    Ended,

    /// <summary>The window or the program was already gone (or the PID now belongs to another program).</summary>
    Gone,

    /// <summary>The rules do not allow it now (<see cref="WindowActionOutcome.Block"/> says why).</summary>
    Blocked,

    /// <summary>A program that runs as administrator, and the permission of the General screen is not there.</summary>
    NotAllowed,

    /// <summary>The scheduled task refused (its own checks, docs/adr/0017-fechar-jogo-de-administrador.md).</summary>
    Refused,

    /// <summary>It did not work: Windows refused, or the program is still there after "end".</summary>
    Failed,
}

/// <summary>The result of one action.</summary>
/// <param name="Status">How it went.</param>
/// <param name="ProcessName">The program, for the screen and the log (never the title).</param>
/// <param name="Block">With <see cref="WindowActionStatus.Blocked"/>, why.</param>
public sealed record WindowActionOutcome(WindowActionStatus Status, string? ProcessName = null, WindowActionBlock Block = WindowActionBlock.None);

/// <summary>
/// Does what X and Y ask on the Windows screen (docs/adr/0021-tela-janelas-do-overlay.md).
/// Every rule is checked again at the moment of acting, not only when the list was drawn: the
/// window is looked up again by its handle and its process by PID and start time (Windows reuses
/// PIDs), and the settings and the session are read then. A paused game must be let go by the
/// caller first: a frozen program does not answer a request to close.
/// </summary>
public sealed class WindowActionService
{
    private const string Area = "windows";

    /// <summary>How long "end" waits for a program that runs as administrator to be gone.</summary>
    public static readonly TimeSpan ElevatedExitWait = TimeSpan.FromSeconds(3);

    private readonly IDesktopWindowList _list;
    private readonly IGameWindowController _windows;
    private readonly IProcessController _processes;
    private readonly ICurrentSettingsProvider _settings;
    private readonly SessionStatusReader _session;
    private readonly IElevatedGameCloser _elevated;
    private readonly IDiagnosticLog _log;

    public WindowActionService(
        IDesktopWindowList list,
        IGameWindowController windows,
        IProcessController processes,
        ICurrentSettingsProvider settings,
        SessionStatusReader session,
        IElevatedGameCloser? elevated = null,
        IDiagnosticLog? log = null)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(processes);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(session);

        _list = list;
        _windows = windows;
        _processes = processes;
        _settings = settings;
        _session = session;
        _elevated = elevated ?? NoElevatedGameCloser.Instance;
        _log = log ?? NullDiagnosticLog.Instance;
    }

    /// <summary>The windows on the desktop now.</summary>
    public IReadOnlyList<DesktopWindow> List() => _list.List();

    /// <summary>The rules in effect now: the settings in use and, during a stream, when it began.</summary>
    public async Task<WindowRules> ReadRulesAsync(CancellationToken cancellationToken)
    {
        SessionStatus status = await _session.ReadAsync(cancellationToken).ConfigureAwait(false);
        DateTimeOffset? since = status.Kind == SessionStatusKind.Active ? status.Since : null;
        return new WindowRules(_settings.Current, since);
    }

    /// <summary>X: asks the window to close, like clicking its X.</summary>
    public async Task<WindowActionOutcome> CloseAsync(DesktopWindow target, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(target);

        var (current, _, refusal) = await RecheckAsync(WindowAction.Close, target, cancellationToken).ConfigureAwait(false);
        if (current?.Process is not { } process)
        {
            return refusal!;
        }

        if (current.Elevated)
        {
            ElevatedCloseAttempt attempt = await _elevated.RunAsync(ElevatedCloseOperation.Close, process, cancellationToken).ConfigureAwait(false);
            return FromTask(attempt, process, "asked '" + process.Name + "' (runs as administrator) to close through the scheduled task", WindowActionStatus.Requested);
        }

        switch (_windows.RequestCloseWindow(process, current.Handle))
        {
            case WindowCloseResult.Sent:
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.WindowCloseAsked, "asked '" + process.Name + "' to close its window");
                return new WindowActionOutcome(WindowActionStatus.Requested, process.Name);
            case WindowCloseResult.Gone:
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.WindowGone, "'" + process.Name + "' was already gone");
                return new WindowActionOutcome(WindowActionStatus.Gone, process.Name);
            default:
                _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.WindowCloseNotDelivered, "Windows did not deliver the request to close to '" + process.Name + "'");
                return new WindowActionOutcome(WindowActionStatus.Failed, process.Name);
        }
    }

    /// <summary>Y: ends the program, with the programs it started unless one of them is protected
    /// (then the program alone), like the close-game combo. A program that was open before the stream always ends alone
    /// (<see cref="EndOpenedBeforeAsync"/>).</summary>
    public async Task<WindowActionOutcome> EndAsync(DesktopWindow target, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(target);

        var (current, tags, refusal) = await RecheckAsync(WindowAction.End, target, cancellationToken).ConfigureAwait(false);
        if (current?.Process is not { } process)
        {
            return refusal!;
        }

        if (current.Elevated)
        {
            ElevatedCloseAttempt attempt = await _elevated.RunAsync(ElevatedCloseOperation.Kill, process, cancellationToken).ConfigureAwait(false);
            var outcome = FromTask(attempt, process, null, WindowActionStatus.Ended);
            if (outcome.Status != WindowActionStatus.Ended)
            {
                return outcome;
            }

            bool goneElevated = await _elevated.WaitForExitAsync(process, ElevatedExitWait, cancellationToken).ConfigureAwait(false);
            if (!goneElevated)
            {
                _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.WindowEndAdminFailed, "could not end '" + process.Name + "' (runs as administrator); it may be protected by anti-cheat");
                return new WindowActionOutcome(WindowActionStatus.Failed, process.Name);
            }

            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.WindowEndedAdmin, "ended '" + process.Name + "' (runs as administrator) through the scheduled task");
            return outcome;
        }

        AppSettings settings = _settings.Current;
        if (tags.HasFlag(WindowTags.StartedBeforeSession))
        {
            return await EndOpenedBeforeAsync(process, settings, cancellationToken).ConfigureAwait(false);
        }

        bool protectedChild = false;
        foreach (var child in _windows.GetDescendants(process))
        {
            if (CloseGameProtection.CheckName(child.Name, settings) != CloseGameProtectionReason.None)
            {
                protectedChild = true;
                _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.WindowProtectedChild, "'" + process.Name + "' started the protected program '" + child.Name + "'; ending only the program itself");
                break;
            }
        }

        bool gone = protectedChild
            ? await _windows.KillProcessAsync(process, cancellationToken).ConfigureAwait(false)
            : await _processes.KillTreeAsync(process, cancellationToken).ConfigureAwait(false);
        if (!gone)
        {
            _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.WindowEndFailed, "could not end '" + process.Name + "'; it may be protected by anti-cheat");
            return new WindowActionOutcome(WindowActionStatus.Failed, process.Name);
        }

        _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.WindowEnded, "ended '" + process.Name + "'");
        return new WindowActionOutcome(WindowActionStatus.Ended, process.Name);
    }

    /// <summary>Ends a program that was open before the stream (CE4), alone: a store that was already open may have started the
    /// game being played. One that started Sunshine, Playnite or this app is left as it is: closing a console takes what runs
    /// inside it along.</summary>
    private async Task<WindowActionOutcome> EndOpenedBeforeAsync(ProcessIdentity process, AppSettings settings, CancellationToken cancellationToken)
    {
        if (_windows.GetDescendants(process).FirstOrDefault(child => CloseGameProtection.StreamNeeds(child.Name, settings)) is { } needed)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.WindowBlocked, "'" + process.Name + "' not touched: it started '" + needed.Name + "', which the stream needs");
            return new WindowActionOutcome(WindowActionStatus.Blocked, process.Name, WindowActionBlock.HoldsStream);
        }

        if (!await _windows.KillProcessAsync(process, cancellationToken).ConfigureAwait(false))
        {
            _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.WindowEndFailed, "could not end '" + process.Name + "', which was open before the stream");
            return new WindowActionOutcome(WindowActionStatus.Failed, process.Name);
        }

        _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.WindowEnded, "ended '" + process.Name + "', which was open before the stream; what it had started was left alone");
        return new WindowActionOutcome(WindowActionStatus.Ended, process.Name);
    }

    /// <summary>Looks the window up again and checks the rules with what is in effect now. Returns
    /// the window as it is now with its marks, or why nothing is done.</summary>
    private async Task<(DesktopWindow? Current, WindowTags Tags, WindowActionOutcome? Refusal)> RecheckAsync(WindowAction action, DesktopWindow target, CancellationToken cancellationToken)
    {
        string? name = target.Process?.Name;
        DesktopWindow? current = null;
        foreach (var window in _list.List())
        {
            if (window.Handle == target.Handle && window.Process is not null && window.Process == target.Process)
            {
                current = window;
                break;
            }
        }

        if (current is null)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.WindowTargetGone, "the window of '" + (name ?? "?") + "' is gone, or now belongs to another program; nothing was done");
            return (null, WindowTags.None, new WindowActionOutcome(WindowActionStatus.Gone, name));
        }

        WindowRules rules = await ReadRulesAsync(cancellationToken).ConfigureAwait(false);
        WindowActionBlock block = WindowActionPolicy.Check(action, current, rules);
        if (block != WindowActionBlock.None)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.WindowBlocked, "'" + (name ?? "?") + "' not touched: " + block);
            return (null, WindowTags.None, new WindowActionOutcome(WindowActionStatus.Blocked, name, block));
        }

        return (current, WindowActionPolicy.Tags(current, rules), null);
    }

    /// <summary>Turns the answer of the scheduled task into an outcome, and logs it.</summary>
    private WindowActionOutcome FromTask(ElevatedCloseAttempt attempt, ProcessIdentity process, string? doneLog, WindowActionStatus done)
    {
        switch (attempt.Status)
        {
            case ElevatedCloseStatus.NotAllowed:
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.WindowNotAllowed, "'" + process.Name + "' runs as administrator and the permission on the General screen is not there; nothing was done" + attempt.LogSuffix);
                return new WindowActionOutcome(WindowActionStatus.NotAllowed, process.Name);
            case ElevatedCloseStatus.Failed:
                _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.WindowTaskNotStarted, "the Task Scheduler did not start the task for '" + process.Name + "'");
                return new WindowActionOutcome(WindowActionStatus.Failed, process.Name);
            case ElevatedCloseStatus.Finished when attempt.ExitCode is { } code && code != (int)ElevatedCloseReason.Done:
                if (code == (int)ElevatedCloseReason.NotFound)
                {
                    _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.WindowGone, "'" + process.Name + "' was already gone");
                    return new WindowActionOutcome(WindowActionStatus.Gone, process.Name);
                }

                _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.WindowTaskRefused, "the scheduled task refused '" + process.Name + "': " + ElevatedCloseReasons.Describe(code, attempt.Detail));
                return new WindowActionOutcome(WindowActionStatus.Refused, process.Name);
            default:
                if (doneLog is not null)
                {
                    _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.WindowDone, doneLog);
                }

                return new WindowActionOutcome(done, process.Name);
        }
    }
}

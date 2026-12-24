using SunshineHelper.Application.Channel;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Pause;

/// <summary>
/// Freezes the game while the overlay is open, so a game that reads the controller in the
/// background stops reacting, and makes sure it always runs again
/// (docs/adr/0019-pausar-o-jogo-e-combos-menos-intrusivos.md).
/// </summary>
/// <remarks>
/// <para><b>Target.</b> The process of the window that was in front when the overlay opened,
/// with the same protections as closing the game (<see cref="CloseGameProtection"/> and, when
/// the launcher is in front, <see cref="GameTargetFinder"/>). Only that process, never its
/// children.</para>
/// <para><b>Always back.</b> <c>paused.json</c> is written before freezing and deleted after
/// unfreezing. <see cref="ResumeAsync"/> only ever unfreezes the process named there, so it
/// can be called from every exit path (overlay closed, app closing, app starting after a
/// crash, session over) without harm when nothing is frozen. At most one game is frozen at a
/// time, and <see cref="ResumeIfExpiredAsync"/> unfreezes it after <see cref="MaxPause"/>.</para>
/// <para>One operation at a time: a resume asked while a pause is still running waits for it.</para>
/// <para>This part freezes, on its own or through the administrator task. Which game (<c>.Target.cs</c>), letting it run again
/// (<c>.Resume.cs</c>) and the record on disk (<c>.Record.cs</c>) have a part each (ROADMAP REF10).</para>
/// </remarks>
public sealed partial class GamePauseService : IDisposable
{
    /// <summary>Longest a game stays frozen with the overlay open before it runs again on its own.</summary>
    public static readonly TimeSpan MaxPause = TimeSpan.FromMinutes(10);

    private const string Area = "pause";

    private readonly IGameWindowController _windows;
    private readonly IProcessPauser _pauser;
    private readonly ISessionSnapshotStore _store;
    private readonly ICurrentSettingsProvider _settings;
    private readonly SessionStatusReader _session;
    private readonly TimeProvider _time;
    private readonly IDiagnosticLog _log;
    private readonly IElevatedGameCloser? _elevated;
    private readonly PauseTargetResolver? _targets;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private volatile ProcessIdentity? _paused;
    private volatile bool _throughTask;
    private ProcessIdentity? _bringToFront;
    private bool _frontTaken;

    public GamePauseService(
        IGameWindowController windows,
        IProcessPauser pauser,
        ISessionSnapshotStore store,
        ICurrentSettingsProvider settings,
        SessionStatusReader session,
        TimeProvider? timeProvider = null,
        IDiagnosticLog? log = null,
        IElevatedGameCloser? elevated = null,
        PauseTargetResolver? targets = null)
    {
        ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(pauser);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(session);

        _windows = windows;
        _pauser = pauser;
        _store = store;
        _settings = settings;
        _session = session;
        _time = timeProvider ?? TimeProvider.System;
        _log = log ?? NullDiagnosticLog.Instance;
        _elevated = elevated;
        _targets = targets;
    }

    /// <summary>True while a request to pause is going through the administrator task (slower than
    /// freezing directly): the overlay waits longer for it before it opens (Q2b).</summary>
    public bool PausingThroughTask => _throughTask;

    /// <summary>True while a game frozen by this app is frozen (for the overlay's status line).</summary>
    public bool IsPaused => _paused is not null;

    /// <summary>The game this app froze, or null.</summary>
    public ProcessIdentity? FrozenProcess => _paused;

    /// <summary>True when <paramref name="process"/> is the game this app froze (same process id
    /// and name: a process id is only reused after the process is gone).</summary>
    public bool IsPausedGame(ProcessIdentity? process) =>
        process is not null && _paused is { } paused && IsSame(paused, process.Id, process.Name);

    /// <summary>Freezes the game behind the overlay. <paramref name="foreground"/> is the window
    /// that was in front just before the overlay opened (after that, the overlay is in front).</summary>
    public async Task<PauseResult> PauseAsync(ForegroundWindow foreground, CancellationToken cancellationToken) =>
        (await PauseWithDetailAsync(foreground, cancellationToken).ConfigureAwait(false)).Result;

    /// <summary>Same as <see cref="PauseAsync"/>, with the reason of a refusal by protection (for the
    /// diagnostic line of each opening of the overlay).</summary>
    public Task<PauseOutcome> PauseWithDetailAsync(ForegroundWindow foreground, CancellationToken cancellationToken) =>
        PauseCoreAsync(foreground, bringToFront: null, cancellationToken);

    /// <summary>Same, and, when the freeze goes through the administrator task, the same run brings the window of
    /// <paramref name="app"/> to the front (section 8 of docs/adr/0017-fechar-jogo-de-administrador.md).
    /// <see cref="PauseOutcome.FrontTaken"/> says whether it did.</summary>
    public Task<PauseOutcome> PauseAndBringForwardAsync(ForegroundWindow foreground, ProcessIdentity app, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(app);
        return PauseCoreAsync(foreground, app, cancellationToken);
    }

    private async Task<PauseOutcome> PauseCoreAsync(ForegroundWindow foreground, ProcessIdentity? bringToFront, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(foreground);

        // The pause is the rule (ADR 0029); the user's exceptions are the way out.
        AppSettings settings = _settings.Current;
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _throughTask = false;
            _bringToFront = bringToFront;
            _frontTaken = false;

            // A pause that could not be undone earlier comes first: never two frozen games.
            if (await ResumeCoreAsync("before a new pause", cancellationToken).ConfigureAwait(false) == ResumeResult.Failed)
            {
                _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.PauseSkipped, "not paused: a game paused earlier could not be resumed yet");
                return new PauseOutcome(PauseResult.PreviousStillPaused);
            }

            SessionStatus status = await _session.ReadAsync(cancellationToken).ConfigureAwait(false);
            if (status.Kind != SessionStatusKind.Active || status.Since is not { } sessionStartedAt)
            {
                return new PauseOutcome(PauseResult.NoSession);
            }

            string? source = null;
            GameCandidate? game;
            PauseOutcome refused;
            if (_targets is not null)
            {
                (game, refused, source) = FindTarget(foreground, sessionStartedAt, settings, _targets);
            }
            else
            {
                (game, refused) = FindGame(foreground, sessionStartedAt, settings);
            }

            if (game is null)
            {
                return refused;
            }

            if (settings.Controller.Overlay.IsPauseException(game.Process.Name))
            {
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.PauseSkipped, "not paused: '" + game.Process.Name + "' is in the pause exceptions");
                return new PauseOutcome(PauseResult.Excepted, "it is in the pause exceptions", source);
            }

            if (game.Elevated && _elevated is null)
            {
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.PauseAdminGame, "'" + game.Process.Name + "' runs as administrator and cannot be paused here; the overlay works without the pause");
                return new PauseOutcome(PauseResult.Elevated);
            }

            PauseResult frozen = await FreezeAsync(game, cancellationToken).ConfigureAwait(false);
            return new PauseOutcome(frozen, Source: source) { FrontTaken = _frontTaken };
        }
        finally
        {
            _throughTask = false;
            _gate.Release();
        }
    }

    public void Dispose() => _gate.Dispose();

    private async Task<PauseResult> FreezeAsync(GameCandidate game, CancellationToken cancellationToken)
    {
        // Written first: if the app dies right after freezing, the next start finds the record
        // and unfreezes the game. A record without a frozen game only costs one harmless resume.
        try
        {
            await _store.WriteAtomicAsync(
                PausedGameSerializer.Serialize(PausedGame.From(game.Process, game.Elevated, _time.GetUtcNow())),
                cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.PauseSkipped, "not paused: paused.json could not be written (" + ex.Message + ")");
            return PauseResult.NotSaved;
        }

        ProcessPauseResult result = game.Elevated ? ProcessPauseResult.Denied : _pauser.Freeze(game.Process);
        if (result == ProcessPauseResult.Denied && _elevated is not null)
        {
            _throughTask = true;

            // Windows refuses to freeze a program that runs as administrator, and the app cannot
            // always tell it is one beforehand (the process can be opened, the window cannot be
            // reached). Either way the same request goes through the task, as closing does.
            if (!game.Elevated)
            {
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.PauseAdminGame, "Windows refused to pause '" + game.Process.Name + "' directly; trying through the scheduled task (administrator game)");
                try
                {
                    await _store.WriteAtomicAsync(
                        PausedGameSerializer.Serialize(PausedGame.From(game.Process, elevated: true, _time.GetUtcNow())),
                        cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    await ForgetAsync(cancellationToken).ConfigureAwait(false);
                    _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.PauseSkipped, "not paused: paused.json could not be written (" + ex.Message + ")");
                    return PauseResult.NotSaved;
                }
            }

            (result, bool allowed) = await FreezeThroughTaskAsync(game.Process, cancellationToken).ConfigureAwait(false);
            if (!allowed)
            {
                await ForgetAsync(cancellationToken).ConfigureAwait(false);
                return PauseResult.Elevated;
            }
        }

        if (result == ProcessPauseResult.Done)
        {
            _paused = game.Process;
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.PauseApplied, "paused '" + game.Process.Name + "' while the overlay is open");
            await FreezeLauncherAsync(game, cancellationToken).ConfigureAwait(false);
            return PauseResult.Paused;
        }

        await ForgetAsync(cancellationToken).ConfigureAwait(false);
        if (result == ProcessPauseResult.Gone)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.PauseSkipped, "not paused: '" + game.Process.Name + "' is gone");
            return PauseResult.Gone;
        }

        _log.Write(
            DiagnosticLevel.Warning,
            Area,
            DiagnosticEvents.PauseSkipped,
            result == ProcessPauseResult.Denied
                ? "not paused: Windows refused to pause '" + game.Process.Name + "' (some anti-cheat does that); the overlay works without the pause"
                : "not paused: pausing '" + game.Process.Name + "' failed; the overlay works without the pause");
        return PauseResult.Failed;
    }

    /// <summary>
    /// Q3b (docs/adr/0030): with the game frozen, the launcher
    /// (Playnite, which also reads the controller) is frozen too, so it cannot take the buttons from
    /// the overlay. Never fails the pause: any refusal is logged and the game stays frozen alone.
    /// The record is rewritten with the launcher before freezing it, and back without it when
    /// freezing did not happen.
    /// </summary>
    private async Task FreezeLauncherAsync(GameCandidate game, CancellationToken cancellationToken)
    {
        if (_targets is null)
        {
            return;
        }

        IReadOnlyList<FoundProcess> running = _targets.RunningLaunchers(_settings.Current);
        if (running.Count == 0)
        {
            return;
        }

        if (running.Count > 1)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.LauncherNotPaused, "launcher not paused: more than one launcher program is running; the app does not guess");
            return;
        }

        FoundProcess launcher = running[0];
        if (launcher.Elevated || launcher.Process.Id == game.Process.Id)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.LauncherNotPaused, "launcher not paused: '" + launcher.Process.Name + "' runs as administrator or is the game itself");
            return;
        }

        PausedGame gameOnly = PausedGame.From(game.Process, game.Elevated || _throughTask, _time.GetUtcNow());
        if (!await TryWriteAsync(gameOnly with { Launcher = PausedProcess.From(launcher.Process) }, cancellationToken).ConfigureAwait(false))
        {
            _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.LauncherNotPaused, "launcher not paused: paused.json could not be written");
            return;
        }

        ProcessPauseResult result = _pauser.Freeze(launcher.Process);
        if (result == ProcessPauseResult.Done)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.LauncherPaused, "paused the launcher '" + launcher.Process.Name + "' too");
            return;
        }

        await TryWriteAsync(gameOnly, cancellationToken).ConfigureAwait(false);
        _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.LauncherNotPaused, "launcher not paused: '" + launcher.Process.Name + "' " + (result == ProcessPauseResult.Gone ? "is gone" : "refused or failed") + "; the game stays paused alone");
    }

    /// <summary>
    /// Freezes or unfreezes a game that runs as administrator through the scheduled task the user
    /// allowed on the General screen (docs/adr/0017-fechar-jogo-de-administrador.md); the auxiliary
    /// checks its own rules again before acting. <c>Allowed</c> is false when the permission is not
    /// there or is from a version that does not know the operation yet.
    /// </summary>
    /// <remarks>An answer that was not read in time counts as done after a freeze (the record stays,
    /// so the game is unfrozen later either way) and as failed after an unfreeze (the record stays,
    /// so the unfreeze is tried again): unfreezing a process that is not frozen changes nothing,
    /// and a game is never left frozen with no record to undo it.</remarks>
    private async Task<(ProcessPauseResult Result, bool Allowed)> RunTaskAsync(
        ElevatedCloseOperation operation, ProcessIdentity process, CancellationToken cancellationToken)
    {
        if (_elevated is null)
        {
            return (ProcessPauseResult.Denied, false);
        }

        ElevatedCloseAttempt attempt = await _elevated.RunAsync(operation, process, cancellationToken).ConfigureAwait(false);
        return Interpret(operation, process, attempt);
    }

    /// <summary>Freezes through the task, together with bringing the overlay forward when asked. Any answer of
    /// that one run that does not say what happened to the game (an older auxiliary, a refusal) falls back to
    /// the freeze alone, as before.</summary>
    private async Task<(ProcessPauseResult Result, bool Allowed)> FreezeThroughTaskAsync(ProcessIdentity game, CancellationToken cancellationToken)
    {
        if (_bringToFront is not { } app || _elevated is null)
        {
            return await RunTaskAsync(ElevatedCloseOperation.Suspend, game, cancellationToken).ConfigureAwait(false);
        }

        ElevatedCloseAttempt attempt = await _elevated.SuspendAndFocusAsync(game, app, cancellationToken).ConfigureAwait(false);
        if (attempt.Status != ElevatedCloseStatus.Finished)
        {
            return Interpret(ElevatedCloseOperation.Suspend, game, attempt);
        }

        int code = attempt.ExitCode ?? -1;
        switch ((ElevatedCloseReason)code)
        {
            case ElevatedCloseReason.Done:
                _frontTaken = true;
                return (ProcessPauseResult.Done, true);
            case ElevatedCloseReason.FrozenNotInFront:
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.PauseAdminGame, "'" + game.Name + "' is paused, but the same run did not bring the overlay to the front");
                return (ProcessPauseResult.Done, true);
            case ElevatedCloseReason.NotFound:
                return (ProcessPauseResult.Gone, true);
            default:
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.PauseAdminGame, "the scheduled task did not pause and bring the overlay forward in one run (" + ElevatedCloseReasons.Describe(code, attempt.Detail) + "); pausing alone");
                return await RunTaskAsync(ElevatedCloseOperation.Suspend, game, cancellationToken).ConfigureAwait(false);
        }
    }

    private (ProcessPauseResult Result, bool Allowed) Interpret(ElevatedCloseOperation operation, ProcessIdentity process, ElevatedCloseAttempt attempt)
    {
        switch (attempt.Status)
        {
            case ElevatedCloseStatus.NotAllowed:
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.PauseAdminGame, "'" + process.Name + "' runs as administrator; on the General screen, use 'Allow closing administrator games' to pause it too" + attempt.LogSuffix);
                return (ProcessPauseResult.Denied, false);
            case ElevatedCloseStatus.Unknown when operation == ElevatedCloseOperation.Resume:
                // Unfreezing a process that is not frozen changes nothing, so the record stays and
                // the resume is tried again (overlay opened, app started), rather than dropping it
                // and leaving the game frozen with nothing to undo it.
                _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.PauseAdminGame, "the scheduled task did not answer in time for '" + process.Name + "'; the resume will be tried again");
                return (ProcessPauseResult.Failed, true);
            case ElevatedCloseStatus.Unknown:
                _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.PauseAdminGame, "the scheduled task did not answer in time for '" + process.Name + "'; counting it as done");
                return (ProcessPauseResult.Done, true);
            case ElevatedCloseStatus.Failed:
                _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.PauseAdminGame, "the Task Scheduler did not start the task for '" + process.Name + "'");
                return (ProcessPauseResult.Failed, true);
        }

        int code = attempt.ExitCode ?? -1;
        switch ((ElevatedCloseReason)code)
        {
            case ElevatedCloseReason.Done:
                return (ProcessPauseResult.Done, true);
            case ElevatedCloseReason.NotFound:
                return (ProcessPauseResult.Gone, true);
            case ElevatedCloseReason.BadArguments:
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.PauseAdminGame, "the administrator permission is from an older version that cannot pause; on the General screen, use 'Update'");
                return (ProcessPauseResult.Denied, false);
            default:
                _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.PauseAdminGame, "the scheduled task did not act on '" + process.Name + "': " + ElevatedCloseReasons.Describe(code, attempt.Detail));
                return (ProcessPauseResult.Failed, true);
        }
    }

    private static bool IsSame(ProcessIdentity paused, int id, string name) =>
        paused.Id == id && string.Equals(paused.Name, name, StringComparison.OrdinalIgnoreCase);

    internal static string Describe(CloseGameProtectionReason reason) => reason switch
    {
        CloseGameProtectionReason.Fixed => "Windows, Sunshine or this app",
        CloseGameProtectionReason.UserList => "on the protected list",
        CloseGameProtectionReason.StartedBeforeSession => "it was open before the stream",
        _ => "protected",
    };
}

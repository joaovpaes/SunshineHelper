using System.Globalization;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.Session;

/// <summary>
/// Runs a session: capture the environment, write it down, apply the profile, and put
/// everything back afterwards — or after a crash, or after a reboot
/// (docs/adr/0002-arquitetura-do-nucleo.md, "Snapshot atômico e orquestrador").
/// </summary>
/// <remarks>
/// <para>
/// Two rules shape everything here. Nothing is changed before the snapshot is safely on
/// disk, because without it there is no way back. And the snapshot is rewritten around
/// every single step, because a crash halfway through has to leave behind an accurate
/// record of which modules actually touched the environment: reverting a module that was
/// never applied would move a value the profile said to leave alone.
/// </para>
/// <para>
/// Modules are never trusted to behave. One that throws is treated exactly like one that
/// reports a failure. A module that fails to apply is put back on its own and the session
/// goes on with the others, as a warning (docs/adr/0011-falha-parcial-e-sessao-presa.md):
/// a missing FPS cap should not cost the user the resolution and HDR as well. Everything
/// goes back at once only when there is no safe way forward — the state could not be
/// read, the snapshot could not be written, the failed module could not be put back, or
/// the apply itself was cancelled.
/// </para>
/// <para>
/// This part begins a session and has what every step uses. Changing the environment in the middle of it
/// (<c>SessionOrchestrator.Change.cs</c>) and putting everything back (<c>SessionOrchestrator.Restore.cs</c>) have a part each.
/// </para>
/// </remarks>
public sealed partial class SessionOrchestrator
{
    private readonly IEnvironmentModule[] _modules;
    private readonly Dictionary<string, IEnvironmentModule> _modulesById;
    private readonly ISessionSnapshotStore _store;
    private readonly IBootIdentityProvider _bootIdentityProvider;
    private readonly TimeProvider _timeProvider;
    private readonly IDiagnosticLog _log;

    public SessionOrchestrator(
        IEnumerable<IEnvironmentModule> modules,
        ISessionSnapshotStore store,
        IBootIdentityProvider bootIdentityProvider,
        IDiagnosticLog? log = null)
        : this(modules, store, bootIdentityProvider, TimeProvider.System, log)
    {
    }

    public SessionOrchestrator(
        IEnumerable<IEnvironmentModule> modules,
        ISessionSnapshotStore store,
        IBootIdentityProvider bootIdentityProvider,
        TimeProvider timeProvider,
        IDiagnosticLog? log = null)
    {
        ArgumentNullException.ThrowIfNull(modules);

        _modules = modules.OrderBy(module => module.Order).ToArray();
        _modulesById = _modules.ToDictionary(module => module.Id, StringComparer.Ordinal);
        _store = store;
        _bootIdentityProvider = bootIdentityProvider;
        _timeProvider = timeProvider;
        _log = log ?? NullDiagnosticLog.Instance;
    }

    /// <summary>True when a session snapshot is on disk: a session is in progress, or one
    /// was left behind that was never put back.</summary>
    public bool HasSessionOnDisk => _store.Exists();

    /// <summary>Id of the session in the snapshot on disk; null when there is none or it
    /// cannot be read. Lets a caller that decided to end "this" session check, once it
    /// has its turn, that it is still the same one.</summary>
    public async Task<string?> ReadSessionIdAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            string? content = await _store.ReadAsync(cancellationToken).ConfigureAwait(false);
            return content is null ? null : SessionSnapshotSerializer.Deserialize(content).SessionId;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SnapshotFormatException)
        {
            Log(DiagnosticLevel.Warning, DiagnosticEvents.SnapshotNotRead, "snapshot not read, so the session on disk is unknown: " + ex.Message);
            return null;
        }
    }

    /// <summary>Client and start of the stream in the snapshot on disk; null when there is
    /// none or it cannot be read. Read before a disconnect reverts it, so a <c>/resume</c>
    /// can keep the start (addendum 8 of docs/adr/0016-fechar-jogo-pelo-controle.md).</summary>
    public async Task<StreamOrigin?> ReadStreamOriginAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            string? content = await _store.ReadAsync(cancellationToken).ConfigureAwait(false);
            if (content is null)
            {
                return null;
            }

            SessionSnapshot snapshot = SessionSnapshotSerializer.Deserialize(content);
            return new StreamOrigin(snapshot.ClientName, snapshot.StreamStart, snapshot.Client?.GatedApp ?? false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SnapshotFormatException)
        {
            Log(DiagnosticLevel.Warning, DiagnosticEvents.SnapshotNotRead, "snapshot not read, so the start of the stream is unknown: " + ex.Message);
            return null;
        }
    }

    /// <summary>Applies <paramref name="profile"/> for the client in
    /// <paramref name="request"/>, after writing down everything it is about to
    /// change.</summary>
    public Task<SessionApplyResult> ApplyAsync(
        ClientProfile profile,
        ClientRequest request,
        CancellationToken cancellationToken = default) =>
        ApplyAsync(profile, request, streamStartedAt: null, cancellationToken);

    /// <inheritdoc cref="ApplyAsync(ClientProfile, ClientRequest, CancellationToken)"/>
    /// <param name="streamStartedAt">When the stream began, for a <c>/resume</c> of the same
    /// client; null for a fresh stream.</param>
    public async Task<SessionApplyResult> ApplyAsync(
        ClientProfile profile,
        ClientRequest request,
        DateTimeOffset? streamStartedAt,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(request);

        long startedAt = _timeProvider.GetTimestamp();

        // A snapshot already on disk means a session is in progress or was left behind.
        // Capturing now would record the environment this app itself changed as if it
        // were the user's own, and the way back would be lost for good.
        if (_store.Exists())
        {
            Log(DiagnosticLevel.Warning, "apply refused: a session snapshot is already on disk");
            return new SessionApplyResult
            {
                Status = SessionApplyStatus.Refused,
                ErrorMessage = "Já existe uma sessão registrada. Restaure a anterior antes de começar outra.",
                Elapsed = Elapsed(startedAt),
            };
        }

        var desired = DesiredEnvironmentResolver.Resolve(profile, request);
        Log(
            DiagnosticLevel.Info,
            string.Create(
                CultureInfo.InvariantCulture,
                $"apply start: profile '{profile.Id}', resolution {Describe(desired.Resolution)}, hdr {Describe(desired.Hdr)}, fps limit {Describe(desired.FpsLimit)}, launcher delay {Describe(desired.LauncherDelayMs)}, gated app {desired.GatedApp}"));

        var captured = new List<CapturedModule>(_modules.Length);
        foreach (var module in _modules)
        {
            ModuleSnapshot moduleSnapshot;
            try
            {
                moduleSnapshot = await module.CaptureAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                // Nothing has been changed yet, and a module whose state cannot be read
                // has no way back: the session does not start.
                return ApplyFailed(
                    startedAt,
                    $"Não foi possível ler o estado atual de '{module.Id}': {ex.Message}",
                    environmentRestored: true);
            }

            captured.Add(new CapturedModule
            {
                ModuleId = module.Id,
                Order = module.Order,
                SurvivesReboot = module.SurvivesReboot,
                ApplyState = ModuleApplyState.Pending,
                Snapshot = moduleSnapshot,
            });
        }

        var snapshot = SessionSnapshot.Create(
            NewSessionId(),
            CurrentBoot() ?? BootIdentity.Unknown,
            _timeProvider.GetUtcNow(),
            captured,
            profile.Id,
            request.Name,
            request,
            new ActiveEnvironment { ProfileId = profile.Id, Environment = desired }) with
        {
            StreamStartedAt = streamStartedAt,
        };

        string? writeError = await TryWriteAsync(snapshot, cancellationToken).ConfigureAwait(false);
        if (writeError is not null)
        {
            return ApplyFailed(
                startedAt,
                $"Não foi possível gravar o snapshot da sessão: {writeError}",
                environmentRestored: true);
        }

        List<string> warnings = [];
        List<UserNotice> notices = [];
        foreach (var module in _modules)
        {
            snapshot = snapshot.WithModuleState(module.Id, ModuleApplyState.Applying);

            // Marked before the module runs, so a crash inside it still leaves a record
            // that this module may be half-applied.
            writeError = await TryWriteAsync(snapshot, cancellationToken).ConfigureAwait(false);
            if (writeError is not null)
            {
                snapshot = snapshot.WithModuleState(module.Id, ModuleApplyState.Pending);
                return await RollbackAsync(
                    snapshot,
                    startedAt,
                    $"Não foi possível gravar o snapshot antes de aplicar '{module.Id}': {writeError}",
                    cancellationToken).ConfigureAwait(false);
            }

            ApplyOutcome outcome;
            try
            {
                outcome = await module.ApplyAsync(desired, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                // Includes cancellation: an interrupted apply still has to be undone.
                outcome = ApplyOutcome.Failed(ex.Message);
            }

            Log(
                outcome.Status == ApplyStatus.Failed ? DiagnosticLevel.Error : DiagnosticLevel.Info,
                string.Create(CultureInfo.InvariantCulture, $"apply module '{module.Id}': {outcome.Status}{(outcome.ErrorMessage is { } failure ? " - " + failure : string.Empty)}"));

            snapshot = snapshot.WithModuleState(module.Id, ToApplyState(outcome.Status));

            // A failure here is not fatal: the in-memory snapshot is accurate, and the
            // next write may well succeed.
            _ = await TryWriteAsync(snapshot, cancellationToken).ConfigureAwait(false);

            if (outcome.Status == ApplyStatus.Failed)
            {
                string failureMessage = $"Falha ao aplicar '{module.Id}': {outcome.ErrorMessage}";

                // Cancelled means the app is going away, not that this module has a
                // problem: nothing more is applied and everything goes back, as before.
                if (cancellationToken.IsCancellationRequested)
                {
                    return await RollbackAsync(snapshot, startedAt, failureMessage, cancellationToken).ConfigureAwait(false);
                }

                var entry = snapshot.Modules.First(item => item.ModuleId == module.Id);
                var undo = await RevertModuleAsync(module, entry, cancellationToken).ConfigureAwait(false);
                if (!undo.Reverted)
                {
                    // Its state is unknown now, so the session cannot simply go on without
                    // it. Everything goes back; if this module still cannot, the snapshot
                    // stays for a later attempt, exactly as before.
                    return await RollbackAsync(
                        snapshot,
                        startedAt,
                        $"{failureMessage} (e não foi possível desfazê-lo: {undo.ErrorMessage})",
                        cancellationToken).ConfigureAwait(false);
                }

                snapshot = snapshot.WithModuleState(module.Id, ModuleApplyState.RolledBack);
                _ = await TryWriteAsync(snapshot, cancellationToken).ConfigureAwait(false);

                Log(DiagnosticLevel.Warning, $"module '{module.Id}' put back on its own; the session goes on without it");
                warnings.Add($"'{module.Id}' não foi aplicado nesta sessão: {outcome.ErrorMessage}");
                AddCause(notices, new UserNotice(UserNotice.NotChanged, module.Id), outcome);
                if (undo.ErrorMessage is { } undoWarning)
                {
                    warnings.Add($"'{module.Id}': {undoWarning}");
                    notices.Add(new UserNotice(UserNotice.PartlyRestored, module.Id));
                }
            }
        }

        snapshot = snapshot.WithState(SessionState.Applied);
        string warningSuffix = warnings.Count == 0
            ? string.Empty
            : string.Create(CultureInfo.InvariantCulture, $", with {warnings.Count} warning(s)");
        Log(
            warnings.Count == 0 ? DiagnosticLevel.Info : DiagnosticLevel.Warning,
            string.Create(CultureInfo.InvariantCulture, $"apply done in {Elapsed(startedAt).TotalMilliseconds:0} ms{warningSuffix}"));
        string? finalWriteError = await TryWriteAsync(snapshot, cancellationToken).ConfigureAwait(false);

        List<string> problems = [.. warnings];
        if (finalWriteError is not null)
        {
            problems.Add($"A sessão foi aplicada, mas o snapshot não pôde ser atualizado: {finalWriteError}");
        }

        return new SessionApplyResult
        {
            Status = SessionApplyStatus.Applied,
            Elapsed = Elapsed(startedAt),
            Problems = problems,
            Notices = notices,
        };
    }

    private async Task<string?> TryWriteAsync(SessionSnapshot snapshot, CancellationToken cancellationToken)
    {
        try
        {
            string json = SessionSnapshotSerializer.Serialize(snapshot);
            await _store.WriteAtomicAsync(json, cancellationToken).ConfigureAwait(false);
            return null;
        }
        catch (Exception ex)
        {
            // Written here because most callers go on without this answer.
            Log(DiagnosticLevel.Warning, DiagnosticEvents.SnapshotNotWritten, $"snapshot not written, state {snapshot.State}: {ex.Message}");
            return ex.Message;
        }
    }

    private async Task<string?> TryDeleteAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _store.DeleteAsync(cancellationToken).ConfigureAwait(false);
            return null;
        }
        catch (Exception ex)
        {
            Log(DiagnosticLevel.Warning, DiagnosticEvents.SnapshotNotDeleted, "snapshot not deleted: " + ex.Message);
            return ex.Message;
        }
    }

    private BootIdentity? CurrentBoot()
    {
        try
        {
            return _bootIdentityProvider.GetCurrent();
        }
        catch (Exception ex)
        {
            // Unknown counts as "same boot", which restores everything.
            Log(DiagnosticLevel.Warning, DiagnosticEvents.BootNotIdentified, "boot not identified, so it counts as the same one: " + ex.Message);
            return null;
        }
    }

    private void LogSummary(SessionSnapshot snapshot, RestoreStatus status, bool rebootDetected) =>
        _log.Write(
            status == RestoreStatus.Restored ? DiagnosticLevel.Info : DiagnosticLevel.Warning,
            "orchestrator",
            DiagnosticEvents.SessionSummary,
            SessionSummary.Format(snapshot, _timeProvider.GetUtcNow(), status, rebootDetected));

    private void Log(DiagnosticLevel level, string message) => _log.Write(level, "orchestrator", message);

    private void Log(DiagnosticLevel level, DiagnosticEvent logEvent, string message) => _log.Write(level, "orchestrator", logEvent, message);

    private static string Describe(Resolution? value) => value is null
        ? "unchanged"
        : string.Create(CultureInfo.InvariantCulture, $"{value.Width}x{value.Height}");

    private static string Describe<T>(T? value) => value is null ? "unchanged" : string.Create(CultureInfo.InvariantCulture, $"{value}");

    private TimeSpan Elapsed(long startedAt) => _timeProvider.GetElapsedTime(startedAt);

    private SessionApplyResult ApplyFailed(
        long startedAt,
        string error,
        bool environmentRestored,
        IReadOnlyList<string>? problems = null)
    {
        // Written here because the Trigger may have stopped waiting for this answer (P3).
        Log(DiagnosticLevel.Error, DiagnosticEvents.SessionStartFailed, $"apply failed, environment restored: {environmentRestored} - {error}");
        return new()
        {
            Status = SessionApplyStatus.Failed,
            ErrorMessage = error,
            EnvironmentRestored = environmentRestored,
            Elapsed = Elapsed(startedAt),
            Problems = problems ?? [],
            // The stream still opens: the overlay says the profile did not go in (PV10).
            Notices = [new UserNotice(environmentRestored ? UserNotice.StartFailed : UserNotice.StartFailedNotRestored)],
        };
    }

    private static ModuleApplyState ToApplyState(ApplyStatus status) => status switch
    {
        ApplyStatus.Changed => ModuleApplyState.Applied,
        ApplyStatus.NothingToDo => ModuleApplyState.Skipped,
        _ => ModuleApplyState.Failed,
    };

    private static string NewSessionId() => Guid.NewGuid().ToString("n", CultureInfo.InvariantCulture);
}

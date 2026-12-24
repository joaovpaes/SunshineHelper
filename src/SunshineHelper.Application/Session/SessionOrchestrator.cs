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
/// </remarks>
public sealed class SessionOrchestrator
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

    /// <summary>
    /// Puts <paramref name="active"/> in place in the middle of a session, without
    /// capturing anything again: the state taken before the stream began stays the only
    /// way back (docs/adr/0018-trocar-perfil-no-meio-da-sessao.md).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every module runs again, in order, with the whole new environment: an HDR switch
    /// makes Windows re-apply the saved display mode, so the resolution has to come right
    /// after it, exactly as at the start (docs/adr/0010-hdr-antes-da-resolucao.md).
    /// </para>
    /// <para>
    /// "Leave this alone" here means "as it was before the stream": a module that the
    /// previous environment changed and the new one does not ask for is put back from its
    /// captured state. A module that fails is put back on its own, as at the start
    /// (docs/adr/0011-falha-parcial-e-sessao-presa.md), but one that cannot be put back
    /// does not end the session: it stays marked for the end-of-session revert, and the
    /// rest of what the user is streaming with stays as it is.
    /// </para>
    /// </remarks>
    /// <param name="modulesToLeave">Modules not run at all, such as the launcher, which
    /// has nothing to change in the middle of a session.</param>
    /// <param name="expectedSessionId">When set, the change is refused unless the snapshot
    /// on disk still belongs to this session.</param>
    public async Task<SessionChangeResult> ChangeAsync(
        ActiveEnvironment active,
        IReadOnlySet<string> modulesToLeave,
        string? expectedSessionId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(active);
        ArgumentNullException.ThrowIfNull(modulesToLeave);

        long startedAt = _timeProvider.GetTimestamp();

        SessionSnapshot snapshot;
        try
        {
            string? json = await _store.ReadAsync(cancellationToken).ConfigureAwait(false);
            if (json is null)
            {
                return ChangeRefused(startedAt, "Não há sessão em andamento.");
            }

            snapshot = SessionSnapshotSerializer.Deserialize(json);
        }
        catch (Exception ex)
        {
            return ChangeRefused(startedAt, $"Não foi possível ler o snapshot da sessão: {ex.Message}");
        }

        if (expectedSessionId is not null && !string.Equals(snapshot.SessionId, expectedSessionId, StringComparison.Ordinal))
        {
            return ChangeRefused(startedAt, "A sessão em andamento não é mais a mesma; nada foi mudado.");
        }

        if (snapshot.State != SessionState.Applied)
        {
            // Still being applied after a crash, being reverted, or a revert that failed:
            // the record of what each module did is the one recovery is working from.
            return ChangeRefused(startedAt, "A sessão não está aplicada agora; nada foi mudado.");
        }

        // Which app is streamed belongs to the session, not to the new profile: it comes from the start (PV14).
        var desired = active.Environment with { GatedApp = snapshot.Client?.GatedApp ?? false };
        string profileText = active.ProfileId ?? "-";
        Log(
            DiagnosticLevel.Info,
            string.Create(
                CultureInfo.InvariantCulture,
                $"change start: profile '{profileText}', adjusted {active.Adjusted}, resolution {Describe(desired.Resolution)}, hdr {Describe(desired.Hdr)}, fps limit {Describe(desired.FpsLimit)}"));

        List<string> problems = [];
        List<UserNotice> notices = [];
        bool anyTouched = false;
        bool completed = true;
        foreach (var module in _modules)
        {
            if (modulesToLeave.Contains(module.Id))
            {
                continue;
            }

            CapturedModule? entry = FindEntry(snapshot, module.Id);
            if (entry is null)
            {
                // Added by an update after this session began: it has no captured state
                // to go back to, so it must not change anything now.
                continue;
            }

            bool wasChanged = entry.NeedsRevert;
            var marked = snapshot.WithModuleState(module.Id, ModuleApplyState.Applying);

            // Nothing in this module is touched before the record says it may be.
            string? writeError = await TryWriteAsync(marked, cancellationToken).ConfigureAwait(false);
            if (writeError is not null)
            {
                Log(DiagnosticLevel.Warning, $"change stopped before module '{module.Id}': the snapshot could not be written - {writeError}");
                if (!anyTouched)
                {
                    return ChangeRefused(startedAt, $"Não foi possível gravar o snapshot antes de mudar '{module.Id}': {writeError}");
                }

                problems.Add($"A troca parou antes de '{module.Id}': não foi possível gravar o snapshot ({writeError}).");
                notices.Add(new UserNotice(UserNotice.ChangeIncomplete));
                completed = false;
                break;
            }

            snapshot = marked;
            anyTouched = true;

            ApplyOutcome outcome;
            try
            {
                outcome = await module.ApplyAsync(desired, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                outcome = ApplyOutcome.Failed(ex.Message);
            }

            string outcomeDetail = outcome.ErrorMessage is { } failureText ? " - " + failureText : string.Empty;
            Log(
                outcome.Status == ApplyStatus.Failed ? DiagnosticLevel.Error : DiagnosticLevel.Info,
                string.Create(CultureInfo.InvariantCulture, $"change module '{module.Id}': {outcome.Status}{outcomeDetail}"));

            ModuleApplyState final = await SettleChangedModuleAsync(module, entry, outcome, wasChanged, problems, notices, cancellationToken).ConfigureAwait(false);
            snapshot = snapshot.WithModuleState(module.Id, final);

            // A failure here is not fatal: the in-memory record is accurate, and the next
            // write may well succeed.
            _ = await TryWriteAsync(snapshot, cancellationToken).ConfigureAwait(false);

            if (cancellationToken.IsCancellationRequested)
            {
                problems.Add("A troca foi interrompida porque o app está fechando.");
                notices.Add(new UserNotice(UserNotice.ChangeIncomplete));
                completed = false;
                break;
            }
        }

        if (completed)
        {
            snapshot = snapshot.WithActive(active);
        }

        string? finalWriteError = await TryWriteAsync(snapshot, cancellationToken).ConfigureAwait(false);
        if (finalWriteError is not null)
        {
            problems.Add($"A troca foi feita, mas o snapshot não pôde ser atualizado: {finalWriteError}");
            notices.Add(new UserNotice(UserNotice.ChangeNotRecorded));
        }

        string warningSuffix = problems.Count == 0
            ? string.Empty
            : string.Create(CultureInfo.InvariantCulture, $", with {problems.Count} warning(s)");
        double elapsedMs = Elapsed(startedAt).TotalMilliseconds;
        Log(
            problems.Count == 0 ? DiagnosticLevel.Info : DiagnosticLevel.Warning,
            string.Create(CultureInfo.InvariantCulture, $"change done in {elapsedMs:0} ms{warningSuffix}"));

        return new SessionChangeResult
        {
            Status = SessionChangeStatus.Changed,
            Elapsed = Elapsed(startedAt),
            Problems = problems,
            Notices = notices,
        };
    }

    /// <summary>Decides where one module stands after a mid-session apply, putting it
    /// back from its captured state when the new environment does not want it changed
    /// or when the apply failed.</summary>
    private async Task<ModuleApplyState> SettleChangedModuleAsync(
        IEnvironmentModule module,
        CapturedModule entry,
        ApplyOutcome outcome,
        bool wasChanged,
        List<string> problems,
        List<UserNotice> notices,
        CancellationToken cancellationToken)
    {
        if (outcome.Status == ApplyStatus.Changed)
        {
            return ModuleApplyState.Applied;
        }

        if (outcome.Status == ApplyStatus.NothingToDo && !wasChanged)
        {
            return ModuleApplyState.Skipped;
        }

        var undo = await RevertModuleAsync(module, entry, cancellationToken).ConfigureAwait(false);

        if (outcome.Status == ApplyStatus.NothingToDo)
        {
            if (!undo.Reverted)
            {
                // Still changed, so still reverted at the end of the session.
                problems.Add($"'{module.Id}' não voltou ao valor de antes da transmissão: {undo.ErrorMessage}");
                notices.Add(new UserNotice(UserNotice.NotRestored, module.Id));
                return ModuleApplyState.Failed;
            }

            if (undo.ErrorMessage is { } leaveWarning)
            {
                problems.Add($"'{module.Id}': {leaveWarning}");
                notices.Add(new UserNotice(UserNotice.PartlyRestored, module.Id));
            }

            return ModuleApplyState.Skipped;
        }

        if (!undo.Reverted)
        {
            // Its state is unknown. Unlike at the start, the session goes on: the captured
            // state is still there, and the end of the session tries again.
            problems.Add($"Falha ao aplicar '{module.Id}' ({outcome.ErrorMessage}) e não foi possível desfazê-lo: {undo.ErrorMessage}. Ele volta no fim da sessão.");
            AddCause(notices, new UserNotice(UserNotice.ChangeStuck, module.Id), outcome);
            return ModuleApplyState.Failed;
        }

        Log(DiagnosticLevel.Warning, $"module '{module.Id}' put back on its own after a failed change; the session goes on without it");
        problems.Add($"'{module.Id}' não foi aplicado: {outcome.ErrorMessage}");
        AddCause(notices, new UserNotice(UserNotice.NotChanged, module.Id), outcome);
        if (undo.ErrorMessage is { } undoWarning)
        {
            problems.Add($"'{module.Id}': {undoWarning}");
            notices.Add(new UserNotice(UserNotice.PartlyRestored, module.Id));
        }

        return ModuleApplyState.RolledBack;
    }

    /// <summary>What happened, then why, when the module knows it.</summary>
    private static void AddCause(List<UserNotice> notices, UserNotice what, ApplyOutcome outcome)
    {
        notices.Add(what);
        if (outcome.Notice is { } why)
        {
            notices.Add(why);
        }
    }

    private static CapturedModule? FindEntry(SessionSnapshot snapshot, string moduleId)
    {
        for (int i = 0; i < snapshot.Modules.Count; i++)
        {
            if (string.Equals(snapshot.Modules[i].ModuleId, moduleId, StringComparison.Ordinal))
            {
                return snapshot.Modules[i];
            }
        }

        return null;
    }

    private SessionChangeResult ChangeRefused(long startedAt, string error)
    {
        Log(DiagnosticLevel.Warning, "change refused: " + error);
        return new SessionChangeResult
        {
            Status = SessionChangeStatus.Refused,
            ErrorMessage = error,
            Elapsed = Elapsed(startedAt),
        };
    }

    /// <summary>
    /// Puts the environment back from the snapshot on disk. The same path serves the end
    /// of a session, the startup check and <c>--restore</c>: one way back means one set
    /// of ways to get it wrong.
    /// </summary>
    public Task<SessionRestoreResult> RestoreAsync(CancellationToken cancellationToken = default) =>
        RestoreAsync(new HashSet<string>(StringComparer.Ordinal), cancellationToken);

    /// <summary>
    /// Same as <see cref="RestoreAsync(CancellationToken)"/>, but the modules in
    /// <paramref name="modulesToLeave"/> are not reverted. Used for a plain disconnect
    /// with "revert on disconnect" on: the screen goes back to the user, but the launcher
    /// stays open so a <c>/resume</c> still has an app to return to
    /// (docs/adr/0008-modulo-launcher.md). The snapshot is still cleared afterwards — what
    /// was left alone is, from then on, the user's.
    /// </summary>
    public async Task<SessionRestoreResult> RestoreAsync(
        IReadOnlySet<string> modulesToLeave,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(modulesToLeave);

        string? json;
        try
        {
            json = await _store.ReadAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            return RestoreFailed($"Não foi possível ler o snapshot da sessão: {ex.Message}");
        }

        if (json is null)
        {
            Log(DiagnosticLevel.Info, "restore: no snapshot on disk, nothing to do");
            return new SessionRestoreResult { Status = RestoreStatus.NothingToDo };
        }

        SessionSnapshot snapshot;
        try
        {
            snapshot = SessionSnapshotSerializer.Deserialize(json);
        }
        catch (SnapshotFormatException ex)
        {
            // The file stays: it is the only record of the user's own settings, and a
            // format this build cannot read is not a reason to throw it away.
            return RestoreFailed(ex.Message);
        }

        var plan = RecoveryDecider.Decide(snapshot, CurrentBoot(), _timeProvider.GetUtcNow());
        Log(
            DiagnosticLevel.Info,
            string.Create(
                CultureInfo.InvariantCulture,
                $"restore start: {plan.ModulesToRevert.Count} module(s) to revert, reboot detected: {plan.RebootDetected}, leaving: [{string.Join(", ", modulesToLeave)}]"));

        if (plan.IsEmpty)
        {
            _ = await TryDeleteAsync(cancellationToken).ConfigureAwait(false);
            LogSummary(snapshot, RestoreStatus.Restored, plan.RebootDetected);
            return new SessionRestoreResult
            {
                Status = RestoreStatus.Restored,
                RebootDetected = plan.RebootDetected,
            };
        }

        _ = await TryWriteAsync(snapshot.WithState(SessionState.Reverting), cancellationToken).ConfigureAwait(false);

        var (anyFailed, problems, notices) = await RevertAsync(plan, modulesToLeave, cancellationToken).ConfigureAwait(false);

        if (anyFailed)
        {
            _ = await TryWriteAsync(snapshot.WithState(SessionState.RevertFailed), cancellationToken).ConfigureAwait(false);
            LogSummary(snapshot, RestoreStatus.Failed, plan.RebootDetected);
            return new SessionRestoreResult
            {
                Status = RestoreStatus.Failed,
                RebootDetected = plan.RebootDetected,
                Problems = problems,
                Notices = notices,
            };
        }

        string? deleteError = await TryDeleteAsync(cancellationToken).ConfigureAwait(false);
        if (deleteError is not null)
        {
            problems.Add($"O ambiente voltou ao normal, mas o snapshot não pôde ser apagado: {deleteError}");
            notices.Add(new UserNotice(UserNotice.RecordNotDeleted));
        }

        RestoreStatus finalStatus = problems.Count == 0 ? RestoreStatus.Restored : RestoreStatus.Incomplete;
        LogSummary(snapshot, finalStatus, plan.RebootDetected);
        return new SessionRestoreResult
        {
            Status = finalStatus,
            RebootDetected = plan.RebootDetected,
            Problems = problems,
            Notices = notices,
        };
    }

    private async Task<SessionApplyResult> RollbackAsync(
        SessionSnapshot snapshot,
        long startedAt,
        string error,
        CancellationToken cancellationToken)
    {
        var plan = RecoveryDecider.Decide(snapshot, CurrentBoot(), _timeProvider.GetUtcNow());
        var (anyFailed, problems, _) = await RevertAsync(plan, new HashSet<string>(StringComparer.Ordinal), cancellationToken).ConfigureAwait(false);

        if (anyFailed)
        {
            _ = await TryWriteAsync(snapshot.WithState(SessionState.RevertFailed), cancellationToken).ConfigureAwait(false);
            return ApplyFailed(startedAt, error, environmentRestored: false, problems);
        }

        string? deleteError = await TryDeleteAsync(cancellationToken).ConfigureAwait(false);
        if (deleteError is not null)
        {
            problems.Add($"O ambiente voltou ao normal, mas o snapshot não pôde ser apagado: {deleteError}");
        }

        return ApplyFailed(startedAt, error, environmentRestored: true, problems);
    }

    private async Task<(bool AnyFailed, List<string> Problems, List<UserNotice> Notices)> RevertAsync(
        RecoveryPlan plan,
        IReadOnlySet<string> modulesToLeave,
        CancellationToken cancellationToken)
    {
        var problems = new List<string>();
        var notices = new List<UserNotice>();
        bool anyFailed = false;

        foreach (var captured in plan.ModulesToRevert)
        {
            if (modulesToLeave.Contains(captured.ModuleId))
            {
                continue;
            }

            if (!_modulesById.TryGetValue(captured.ModuleId, out var module))
            {
                // Nothing here can act on it any more, and keeping the snapshot for its
                // sake would block every future session. Reported, not treated as a
                // failure.
                problems.Add($"O módulo '{captured.ModuleId}' não existe mais nesta versão do app e não pôde ser restaurado.");
                notices.Add(new UserNotice(UserNotice.NotRestored, captured.ModuleId));
                continue;
            }

            var outcome = await RevertModuleAsync(module, captured, cancellationToken).ConfigureAwait(false);

            if (!outcome.Reverted)
            {
                // Every module gets its turn even after one fails: the ones that can go
                // back should go back.
                anyFailed = true;
                problems.Add($"Não foi possível restaurar '{captured.ModuleId}': {outcome.ErrorMessage}");
                notices.Add(new UserNotice(UserNotice.NotRestored, captured.ModuleId));
            }
            else if (outcome.ErrorMessage is { } warning)
            {
                problems.Add($"'{captured.ModuleId}': {warning}");
                notices.Add(new UserNotice(UserNotice.PartlyRestored, captured.ModuleId));
            }
        }

        return (anyFailed, problems, notices);
    }

    /// <summary>Reverts one module, never throwing: an exception counts as a failure.</summary>
    private async Task<RevertOutcome> RevertModuleAsync(
        IEnvironmentModule module,
        CapturedModule captured,
        CancellationToken cancellationToken)
    {
        RevertOutcome outcome;
        try
        {
            outcome = await module.RevertAsync(captured.Snapshot, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            outcome = RevertOutcome.Failed(ex.Message);
        }

        Log(
            outcome.Reverted ? DiagnosticLevel.Info : DiagnosticLevel.Error,
            string.Create(CultureInfo.InvariantCulture, $"revert module '{captured.ModuleId}': {(outcome.Reverted ? "ok" : "FAILED")}{(outcome.ErrorMessage is { } detail ? " - " + detail : string.Empty)}"));

        return outcome;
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

    private SessionRestoreResult RestoreFailed(string error)
    {
        // Written here because at startup this answer only reaches the panel and the report.
        Log(DiagnosticLevel.Error, DiagnosticEvents.SnapshotNotRead, "restore failed: " + error);
        return new()
        {
            Status = RestoreStatus.Failed,
            NotRead = true,
            Problems = [error],
            Notices = [new UserNotice(UserNotice.RecordUnreadable)],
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

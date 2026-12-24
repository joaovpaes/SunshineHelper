using System.Globalization;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Session;

/// <summary>Putting everything back: at the end of the session, after a crash or a reboot, and when a session could not
/// begin.</summary>
public sealed partial class SessionOrchestrator
{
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
}

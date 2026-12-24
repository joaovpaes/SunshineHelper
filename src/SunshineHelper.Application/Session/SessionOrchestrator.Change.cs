using System.Globalization;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Session;

/// <summary>Changing the environment in the middle of a session (docs/adr/0018-trocar-perfil-no-meio-da-sessao.md): only what is
/// different moves, and the snapshot keeps the way back.</summary>
public sealed partial class SessionOrchestrator
{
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
}

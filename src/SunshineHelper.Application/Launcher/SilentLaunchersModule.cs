using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Launcher;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Application.Launcher;

/// <summary>
/// Opens the stores' programs silently when a session starts and asks the ones it opened to quit 5 minutes after it
/// ends (E24, addendum E24 of docs/adr/0034-transicoes-sem-windows.md). Unlike <see cref="LauncherModule"/> (the safety
/// net of ADR 0008) it never ends a process.
/// </summary>
/// <remarks>
/// What the app opened lives in <c>launchers-to-close.json</c>, not in the session snapshot: it must outlive the
/// session (the delayed close), a plain disconnect (this module is left alone then, so the game is not closed under
/// the person) and a crash of the app. An entry without a due time belongs to the session; one with a due time is
/// waiting to be closed. A launcher is only closed while it is still the very process the app started.
/// </remarks>
public sealed class SilentLaunchersModule : IEnvironmentModule, IDisposable
{
    public const string ModuleId = "silent-launchers";

    private const string Area = "launcher";

    private const int CurrentPayloadVersion = 1;

    private static readonly TimeSpan _pollInterval = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan _startTimeTolerance = TimeSpan.FromSeconds(1);

    private readonly ILauncherPrograms _programs;
    private readonly IProcessController _processes;
    private readonly ISessionSnapshotStore _file;
    private readonly ICurrentSettingsProvider _settings;
    private readonly IFeatureFlags _flags;
    private readonly Func<bool> _sessionActive;
    private readonly IDiagnosticLog _log;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public SilentLaunchersModule(
        ILauncherPrograms programs,
        IProcessController processes,
        ISessionSnapshotStore file,
        ICurrentSettingsProvider settings,
        IFeatureFlags flags,
        Func<bool> sessionActive,
        IDiagnosticLog log,
        TimeProvider timeProvider)
    {
        _programs = programs;
        _processes = processes;
        _file = file;
        _settings = settings;
        _flags = flags;
        _sessionActive = sessionActive;
        _log = log;
        _timeProvider = timeProvider;
    }

    public string Id => ModuleId;

    public int Order => 7; // After the Playnite session options (6).

    /// <summary>A launcher the app opened does not come back by itself after a restart.</summary>
    public bool SurvivesReboot => false;

    public Task<ModuleSnapshot> CaptureAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new ModuleSnapshot { PayloadVersion = CurrentPayloadVersion, Payload = new JsonObject() });

    public async Task<ApplyOutcome> ApplyAsync(DesiredEnvironment desired, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(desired);

        if (!_flags.IsEnabled(FeatureCatalog.SilentLaunchersKey))
        {
            return ApplyOutcome.NothingToDo();
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // A session that starts before the delay is over takes the launcher over.
            List<OwnedLauncher> owned =
                [.. (await ReadAsync(cancellationToken).ConfigureAwait(false)).Where(IsSameProcess).Select(entry => entry with { Due = null })];

            CurtainLauncher[] installed = [.. LauncherCatalog.All
                .Where(entry => entry.SilentArguments is not null && _programs.PathOf(entry.Launcher) is not null)
                .Select(entry => entry.Launcher)];
            CurtainLauncher[] running = [.. installed.Where(IsRunning)];

            foreach (CurtainLauncher launcher in SilentLaunchRule.ToOpen(installed, running, _settings.Current.Launcher.SilentOpen))
            {
                LauncherEntry entry = LauncherCatalog.Of(launcher);
                if (_programs.Start(_programs.PathOf(launcher)!, entry.SilentArguments!) is not { } started)
                {
                    Log(DiagnosticLevel.Warning, DiagnosticEvents.SilentLauncherNotOpened, $"silent launcher {entry.Id}: could not be opened");
                    continue;
                }

                owned.RemoveAll(other => other.Launcher == launcher);
                owned.Add(new OwnedLauncher(launcher, started.Id, started.StartedAt, Due: null));
                Log(DiagnosticLevel.Info, DiagnosticEvents.SilentLauncherOpened, $"silent launcher {entry.Id}: opened");

                // Written at once: a crash right after must not forget what the app opened.
                await WriteAsync(owned, cancellationToken).ConfigureAwait(false);
            }

            await WriteAsync(owned, cancellationToken).ConfigureAwait(false);

            // "Changed" so that Revert runs at the end of the session and schedules the close.
            return owned.Count > 0 ? ApplyOutcome.Changed() : ApplyOutcome.NothingToDo();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<RevertOutcome> RevertAsync(ModuleSnapshot snapshot, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        await ScheduleCloseAsync(cancellationToken).ConfigureAwait(false);
        return RevertOutcome.Success();
    }

    /// <summary>The stream is over for good: what the app opened is to be closed after the delay. Run by Revert and
    /// by a "Quit" that finds nothing to revert, because a disconnect came first. Safe to run twice. A file that
    /// cannot be written is logged, never a failed restore: the worst case is a launcher left open.</summary>
    public async Task ScheduleCloseAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            List<OwnedLauncher> owned = await ReadAsync(cancellationToken).ConfigureAwait(false);
            LauncherCloseSchedule schedule = LauncherCloseRule.Schedule(
                [.. owned.Where(entry => entry.Due is null && IsSameProcess(entry)).Select(entry => entry.Launcher)],
                _timeProvider.GetUtcNow());

            foreach (CurtainLauncher launcher in schedule.LeftOpen)
            {
                Log(DiagnosticLevel.Info, DiagnosticEvents.SilentLauncherLeftOpen, $"silent launcher {LauncherCatalog.Of(launcher).Id}: no graceful exit known, left open");
            }

            List<OwnedLauncher> next = [];
            foreach (OwnedLauncher entry in owned)
            {
                if (entry.Due is not null)
                {
                    next.Add(entry);
                }
                else if (schedule.Pending.FirstOrDefault(pending => pending.Launcher == entry.Launcher) is { } pending)
                {
                    next.Add(entry with { Due = pending.Due });
                }
            }

            await WriteAsync(next, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log(DiagnosticLevel.Warning, DiagnosticEvents.SilentLauncherFileProblem, "silent launchers: the pending file could not be used - " + ex.Message);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Looks at what is waiting to be closed until the app stops. The first look is right away, so a close
    /// that came due while the app was not running happens at the next start. A look that fails goes to the log and the
    /// next one comes all the same (D-LACO-PARA-NO-ERRO).</summary>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (true)
            {
                await SafeFire.ObserveAsync(LookAsync(cancellationToken), _log, Area, "close the launchers that are due").ConfigureAwait(false);
                await Task.Delay(_pollInterval, _timeProvider, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The app is shutting down.
        }
    }

    private async Task LookAsync(CancellationToken cancellationToken)
    {
        try
        {
            await CloseDueAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log(DiagnosticLevel.Warning, DiagnosticEvents.SilentLauncherFileProblem, "silent launchers: the pending file could not be used - " + ex.Message);
        }
    }

    /// <summary>One look at what is waiting to be closed (<see cref="LauncherCloseRule.Decide"/>).</summary>
    public async Task CloseDueAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            List<OwnedLauncher> owned = await ReadAsync(cancellationToken).ConfigureAwait(false);
            List<OwnedLauncher> next = [];
            foreach (OwnedLauncher entry in owned)
            {
                if (entry.Due is not { } due)
                {
                    next.Add(entry);
                    continue;
                }

                if (Settle(entry, due) is { } kept)
                {
                    next.Add(kept);
                }
            }

            if (!next.SequenceEqual(owned))
            {
                await WriteAsync(next, cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose() => _gate.Dispose();

    /// <summary>The entry to keep; null when it leaves the list.</summary>
    private OwnedLauncher? Settle(OwnedLauncher entry, DateTimeOffset due)
    {
        LauncherEntry launcher = LauncherCatalog.Of(entry.Launcher);
        DateTimeOffset now = _timeProvider.GetUtcNow();
        switch (LauncherCloseRule.Decide(new PendingLauncherClose(entry.Launcher, due), now, _sessionActive(), IsSameProcess(entry)))
        {
            case LauncherCloseDecision.Wait:
                return entry;
            case LauncherCloseDecision.HandOverToSession:
                return entry with { Due = null };
            case LauncherCloseDecision.Close:
                break;
            default:
                return null;
        }

        if (_programs.IsGameRunning(entry.Launcher))
        {
            Log(DiagnosticLevel.Info, DiagnosticEvents.SilentLauncherClosePostponed, $"silent launcher {launcher.Id}: a game is running, the close waits");
            return entry with { Due = now + LauncherCloseRule.Delay };
        }

        bool asked = launcher.GracefulExitArguments is { } arguments
            && _programs.PathOf(entry.Launcher) is { } path
            && _programs.Start(path, arguments) is not null;
        Log(
            asked ? DiagnosticLevel.Info : DiagnosticLevel.Warning,
            asked ? DiagnosticEvents.SilentLauncherCloseAsked : DiagnosticEvents.SilentLauncherLeftOpen,
            $"silent launcher {launcher.Id}: {(asked ? "asked to quit" : "could not be asked to quit, left open")}");
        return null;
    }

    private bool IsRunning(CurtainLauncher launcher) =>
        _processes.FindByNames(KnownLaunchers.ProcessNamesOf(launcher)).Count > 0;

    private bool IsSameProcess(OwnedLauncher entry) =>
        _processes.FindByNames(KnownLaunchers.ProcessNamesOf(entry.Launcher))
            .Any(process => process.Id == entry.ProcessId && (process.StartedAt - entry.StartedAt).Duration() <= _startTimeTolerance);

    /// <summary>A missing or unreadable list is an empty one: the worst case is a launcher left open.</summary>
    private async Task<List<OwnedLauncher>> ReadAsync(CancellationToken cancellationToken)
    {
        if (!_file.Exists() || await _file.ReadAsync(cancellationToken).ConfigureAwait(false) is not { } json)
        {
            return [];
        }

        try
        {
            List<OwnedLauncher> owned = [];
            foreach (JsonObject item in (JsonNode.Parse(json) as JsonArray ?? []).OfType<JsonObject>())
            {
                if (LauncherCatalog.ById(item["id"]?.GetValue<string>() ?? string.Empty) is { } launcher
                    && item["processId"]?.GetValue<int>() is { } processId
                    && TryReadTime(item["startedAt"], out DateTimeOffset startedAt))
                {
                    DateTimeOffset? due = TryReadTime(item["due"], out DateTimeOffset when) ? when : null;
                    owned.Add(new OwnedLauncher(launcher.Launcher, processId, startedAt, due));
                }
            }

            return owned;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
        {
            Log(DiagnosticLevel.Warning, DiagnosticEvents.SilentLauncherFileProblem, "silent launchers: the pending file is damaged and was ignored");
            return [];
        }
    }

    private async Task WriteAsync(List<OwnedLauncher> owned, CancellationToken cancellationToken)
    {
        if (owned.Count == 0)
        {
            if (_file.Exists())
            {
                await _file.DeleteAsync(cancellationToken).ConfigureAwait(false);
            }

            return;
        }

        var array = new JsonArray([.. owned.Select(entry => (JsonNode?)new JsonObject
        {
            ["id"] = LauncherCatalog.Of(entry.Launcher).Id,
            ["processId"] = entry.ProcessId,
            ["startedAt"] = entry.StartedAt.ToString("O", CultureInfo.InvariantCulture),
            ["due"] = entry.Due?.ToString("O", CultureInfo.InvariantCulture),
        })]);
        await _file.WriteAtomicAsync(array.ToJsonString(), cancellationToken).ConfigureAwait(false);
    }

    private static bool TryReadTime(JsonNode? node, out DateTimeOffset value)
    {
        value = default;
        return node?.GetValue<string>() is { } text
            && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out value);
    }

    private void Log(DiagnosticLevel level, DiagnosticEvent code, string message) => _log.Write(level, Area, code, message);

    private sealed record OwnedLauncher(CurtainLauncher Launcher, int ProcessId, DateTimeOffset StartedAt, DateTimeOffset? Due);
}

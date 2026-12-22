using System.Text.Json.Nodes;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Transitions;

/// <summary>
/// Turns on the taskbar's "automatically hide" for the session, so it does not show between the game and Playnite, and
/// puts the person's choice back at the end (E25a, addendum E25 of docs/adr/0034-transicoes-sem-windows.md). A taskbar
/// that already hid itself is never touched; one the person shows again during the session stays shown.
/// </summary>
public sealed class HideTaskbarModule : IEnvironmentModule
{
    public const string ModuleId = "session-taskbar";

    private const int CurrentPayloadVersion = 1;
    private const string AutoHideField = "autoHide";
    private const string LogArea = "taskbar";

    private readonly ITaskbar _taskbar;
    private readonly IFeatureFlags _flags;
    private readonly IDiagnosticLog _log;

    public HideTaskbarModule(ITaskbar taskbar, IFeatureFlags flags, IDiagnosticLog log)
    {
        _taskbar = taskbar;
        _flags = flags;
        _log = log;
    }

    public string Id => ModuleId;

    public int Order => 8; // After the silent launchers (7): reverted first.

    /// <summary>Windows keeps the option across a restart: after a crash the snapshot puts it back at the next login (R3,
    /// ADR 0045).</summary>
    public bool SurvivesReboot => true;

    public Task<ModuleSnapshot> CaptureAsync(CancellationToken cancellationToken)
    {
        bool? autoHide = _taskbar.IsAutoHide();
        return Task.FromResult(new ModuleSnapshot
        {
            PayloadVersion = CurrentPayloadVersion,
            Payload = autoHide is { } value ? new JsonObject { [AutoHideField] = value } : null,
        });
    }

    public Task<ApplyOutcome> ApplyAsync(DesiredEnvironment desired, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(desired);

        // Off, not the Playnite stream (PV14: Desktop keeps its taskbar), already hiding, or no taskbar to ask.
        if (!_flags.IsEnabled(FeatureCatalog.HideTaskbarKey) || !desired.GatedApp || _taskbar.IsAutoHide() is not false)
        {
            return Task.FromResult(ApplyOutcome.NothingToDo());
        }

        if (!_taskbar.SetAutoHide(true))
        {
            return Task.FromResult(ApplyOutcome.Failed("O Windows não aceitou ocultar a barra de tarefas automaticamente."));
        }

        _log.Write(DiagnosticLevel.Info, LogArea, DiagnosticEvents.TaskbarChanged, "taskbar: auto-hide on for the session");
        return Task.FromResult(ApplyOutcome.Changed());
    }

    public Task<RevertOutcome> RevertAsync(ModuleSnapshot snapshot, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (snapshot.PayloadVersion != CurrentPayloadVersion)
        {
            return Task.FromResult(RevertOutcome.Failed(
                $"O snapshot da barra de tarefas foi gravado numa versão ({snapshot.PayloadVersion}) "
                + $"que esta versão do app não lê (esperado {CurrentPayloadVersion})."));
        }

        // Only a taskbar that was shown before is shown again, and only while it still hides: the person may have
        // changed it during the session.
        if (snapshot.Payload?[AutoHideField]?.GetValue<bool>() is not false || _taskbar.IsAutoHide() is not true)
        {
            return Task.FromResult(RevertOutcome.Success());
        }

        if (!_taskbar.SetAutoHide(false))
        {
            _log.Write(DiagnosticLevel.Warning, LogArea, DiagnosticEvents.TaskbarNotRestored, "taskbar: Windows did not take auto-hide off");
            return Task.FromResult(RevertOutcome.Failed("O Windows não aceitou mostrar a barra de tarefas de novo."));
        }

        _log.Write(DiagnosticLevel.Info, LogArea, DiagnosticEvents.TaskbarChanged, "taskbar: auto-hide back off");
        return Task.FromResult(RevertOutcome.Success());
    }
}

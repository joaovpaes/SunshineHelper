using System.Text.Json.Nodes;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Overlay;

/// <summary>
/// Keeps how RTSS's statistics were when the stream started, so the switch of the overlay's home screen (I32) never
/// outlives the session (P2): Capture only reads, Apply changes nothing, Revert puts the statistics back as they were.
/// With the switch off nothing is written down and nothing is ever put back.
/// </summary>
public sealed class RtssOsdModule : IEnvironmentModule
{
    public const string ModuleId = "rtss-osd";

    private const int CurrentPayloadVersion = 1;
    private const string VisibleField = "visible";
    private const string LogArea = "overlay";

    private readonly IRtssOsd _osd;
    private readonly IFeatureFlags _flags;
    private readonly IDiagnosticLog _log;
    private bool _hidePending;

    public RtssOsdModule(IRtssOsd osd, IFeatureFlags flags, IDiagnosticLog log)
    {
        _osd = osd;
        _flags = flags;
        _log = log;
    }

    public string Id => ModuleId;

    public int Order => 11; // After the Playnite input (10): reverted first, it is the quickest.

    /// <summary>RTSS may keep the choice in its own settings: after a crash the snapshot puts it back at the next
    /// start, if RTSS is open by then.</summary>
    public bool SurvivesReboot => true;

    public Task<ModuleSnapshot> CaptureAsync(CancellationToken cancellationToken)
    {
        bool? visible = _flags.IsEnabled(FeatureCatalog.RtssOsdToggleKey) ? _osd.Read() : null;
        _hidePending = visible is not null; // Nothing written down means nothing to put back, so nothing to hide.
        return Task.FromResult(new ModuleSnapshot
        {
            PayloadVersion = CurrentPayloadVersion,
            Payload = visible is { } value ? new JsonObject { [VisibleField] = value } : null,
        });
    }

    /// <summary>A stream starts with the statistics hidden; the overlay turns them on when asked. Only the first apply
    /// after a capture hides them: a profile change applies every module again and must leave the person's choice.
    /// Answers "changed" whenever it can read them, because the orchestrator never reverts a module that had nothing to
    /// do (P2).</summary>
    public Task<ApplyOutcome> ApplyAsync(DesiredEnvironment desired, CancellationToken cancellationToken)
    {
        bool hide = _hidePending;
        _hidePending = false;
        if (!_flags.IsEnabled(FeatureCatalog.RtssOsdToggleKey) || _osd.Read() is not { } visible)
        {
            return Task.FromResult(ApplyOutcome.NothingToDo());
        }

        if (hide && visible)
        {
            bool off = _osd.Change(false) == false;
            _log.Write(
                off ? DiagnosticLevel.Info : DiagnosticLevel.Warning,
                LogArea,
                off ? DiagnosticEvents.RtssOsdChanged : DiagnosticEvents.RtssOsdRefused,
                off ? "rtss-osd: statistics off at the start of the stream" : "rtss-osd: RTSS did not hide the statistics at the start");
        }

        return Task.FromResult(ApplyOutcome.Changed());
    }

    public Task<RevertOutcome> RevertAsync(ModuleSnapshot snapshot, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (snapshot.PayloadVersion != CurrentPayloadVersion)
        {
            return Task.FromResult(RevertOutcome.Failed(
                $"O snapshot das estatísticas do RTSS foi gravado numa versão ({snapshot.PayloadVersion}) "
                + $"que esta versão do app não lê (esperado {CurrentPayloadVersion})."));
        }

        // Nothing written down (switch off, or RTSS closed at the start), RTSS closed now, or already as it was.
        if (snapshot.Payload?[VisibleField]?.GetValue<bool>() is not { } before || _osd.Read() is not { } now || now == before)
        {
            return Task.FromResult(RevertOutcome.Success());
        }

        if (_osd.Change(before) != before)
        {
            _log.Write(DiagnosticLevel.Warning, LogArea, DiagnosticEvents.RtssOsdRefused, "rtss-osd: RTSS did not take the statistics back");
            return Task.FromResult(RevertOutcome.SucceededWithWarning(
                "O RTSS não voltou a " + (before ? "mostrar" : "esconder") + " as estatísticas como antes da transmissão."));
        }

        _log.Write(DiagnosticLevel.Info, LogArea, DiagnosticEvents.RtssOsdChanged, "rtss-osd: statistics back " + (before ? "on" : "off"));
        return Task.FromResult(RevertOutcome.Success());
    }
}

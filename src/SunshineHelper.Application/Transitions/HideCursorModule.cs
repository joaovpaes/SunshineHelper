using System.Text.Json.Nodes;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Transitions;

/// <summary>
/// Hides the mouse pointer for the session, so it shows neither over the game nor over the app's layers, on the PC and in
/// the stream, and has Windows reload the person's pointers at the end (I41,
/// docs/adr/0066-ocultar-o-mouse-na-transmissao.md). The snapshot keeps whether this session hid it, so a crash is
/// undone at the next start even with the switch turned off meanwhile.
/// </summary>
public sealed class HideCursorModule : IEnvironmentModule
{
    public const string ModuleId = "session-cursor";

    private const int CurrentPayloadVersion = 1;
    private const string HideField = "hide";
    private const string LogArea = "cursor";

    private readonly SessionCursor _cursor;
    private readonly IFeatureFlags _flags;
    private readonly IDiagnosticLog _log;

    public HideCursorModule(SessionCursor cursor, IFeatureFlags flags, IDiagnosticLog log)
    {
        _cursor = cursor;
        _flags = flags;
        _log = log;
    }

    public string Id => ModuleId;

    public int Order => 12; // After the RTSS statistics (11): reverted first, so the pointer is back before anything else.

    /// <summary>Windows loads the person's pointers again at the next login.</summary>
    public bool SurvivesReboot => false;

    /// <summary>Nothing to read from Windows (the person's pointers stay saved in their profile): it notes whether this
    /// session will hide the pointer, and then the overlay's "Mouse" row works until the revert (I41b).</summary>
    public Task<ModuleSnapshot> CaptureAsync(CancellationToken cancellationToken)
    {
        bool hide = _flags.IsEnabled(FeatureCatalog.HideCursorKey);
        if (hide)
        {
            _cursor.Arm();
        }

        return Task.FromResult(new ModuleSnapshot
        {
            PayloadVersion = CurrentPayloadVersion,
            Payload = new JsonObject { [HideField] = hide },
        });
    }

    public Task<ApplyOutcome> ApplyAsync(DesiredEnvironment desired, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(desired);

        if (!_flags.IsEnabled(FeatureCatalog.HideCursorKey))
        {
            return Task.FromResult(ApplyOutcome.NothingToDo());
        }

        if (!_cursor.Hide())
        {
            return Task.FromResult(ApplyOutcome.Failed("O Windows não aceitou esconder o mouse."));
        }

        _log.Write(DiagnosticLevel.Info, LogArea, DiagnosticEvents.CursorChanged, "cursor: hidden for the session");
        return Task.FromResult(ApplyOutcome.Changed());
    }

    public Task<RevertOutcome> RevertAsync(ModuleSnapshot snapshot, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (snapshot.PayloadVersion != CurrentPayloadVersion)
        {
            return Task.FromResult(RevertOutcome.Failed(
                $"O snapshot do mouse foi gravado numa versão ({snapshot.PayloadVersion}) "
                + $"que esta versão do app não lê (esperado {CurrentPayloadVersion})."));
        }

        _cursor.Disarm();
        if (snapshot.Payload?[HideField]?.GetValue<bool>() is not true)
        {
            return Task.FromResult(RevertOutcome.Success()); // This session never hid it.
        }

        if (!_cursor.Restore())
        {
            _log.Write(DiagnosticLevel.Warning, LogArea, DiagnosticEvents.CursorNotRestored, "cursor: Windows did not reload the pointers");
            return Task.FromResult(RevertOutcome.Failed("O Windows não aceitou mostrar o mouse de novo."));
        }

        _log.Write(DiagnosticLevel.Info, LogArea, DiagnosticEvents.CursorChanged, "cursor: pointers reloaded");
        return Task.FromResult(RevertOutcome.Success());
    }
}

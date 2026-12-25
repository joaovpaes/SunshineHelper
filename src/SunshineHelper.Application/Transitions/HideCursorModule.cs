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
public sealed class HideCursorModule : IEnvironmentModule, ISessionCover
{
    public const string ModuleId = "session-cursor";

    private const int CurrentPayloadVersion = 1;
    private const string HideField = "hide";
    private const string LogArea = "cursor";

    private readonly SessionCursor _cursor;
    private readonly IFeatureFlags _flags;
    private readonly IDiagnosticLog _log;

    /// <summary>This session's snapshot says to reload the pointers at the end: only then may the apply hide them, also
    /// in a change in the middle with the switch turned on after the start.</summary>
    private volatile bool _mayHide;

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
    /// session may hide the pointer, so the end reloads the pointers. Which app is streamed is only known at the apply
    /// (PV14): a session that never hid it only has Windows reload the person's own pointers, which changes nothing.</summary>
    public Task<ModuleSnapshot> CaptureAsync(CancellationToken cancellationToken)
    {
        bool hide = _flags.IsEnabled(FeatureCatalog.HideCursorKey);
        _mayHide = hide;
        return Task.FromResult(new ModuleSnapshot
        {
            PayloadVersion = CurrentPayloadVersion,
            Payload = new JsonObject { [HideField] = hide },
        });
    }

    /// <summary>Hides the pointer only in the Playnite stream (PV14: Desktop needs the mouse); from then on the overlay's
    /// "Mouse" row works until the revert (I41b). The snapshot already says to reload the pointers at the end.</summary>
    public Task<ApplyOutcome> ApplyAsync(DesiredEnvironment desired, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(desired);

        if (!_mayHide || !_flags.IsEnabled(FeatureCatalog.HideCursorKey) || !desired.GatedApp)
        {
            return Task.FromResult(ApplyOutcome.NothingToDo());
        }

        // A change in the middle of the stream applies again. A pointer that shows by then is the person's choice in the
        // "Mouse" row, or lent for a launcher's window: it stays, and the end reloads the pointers all the same
        // (D-MOUSE-ESCONDE-DE-NOVO). A hidden one is hidden again: Windows may load the pointers when the screen changes.
        if (_cursor.State == false)
        {
            return Task.FromResult(ApplyOutcome.Changed());
        }

        _cursor.Arm();
        if (!_cursor.Hide())
        {
            return Task.FromResult(ApplyOutcome.Failed("O Windows não aceitou esconder o mouse."));
        }

        _log.Write(DiagnosticLevel.Info, LogArea, DiagnosticEvents.CursorChanged, "cursor: hidden for the session");
        return Task.FromResult(ApplyOutcome.Changed());
    }

    public Task UncoverAsync(CancellationToken cancellationToken)
    {
        _cursor.Uncover();
        return Task.CompletedTask;
    }

    public Task CoverAsync(CancellationToken cancellationToken)
    {
        _cursor.Cover();
        return Task.CompletedTask;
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

        _mayHide = false;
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

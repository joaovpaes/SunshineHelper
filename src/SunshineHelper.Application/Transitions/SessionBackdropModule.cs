using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Transitions;

/// <summary>
/// Shows a black window of the app just above the desktop for the session, so the wallpaper and the desktop icons never
/// show between the game and Playnite, and takes it down at the end (E25b, addendum E25 of
/// docs/adr/0034-transicoes-sem-windows.md). Nothing of the PC changes: the wallpaper stays, and the window goes away with
/// the app.
/// </summary>
public sealed class SessionBackdropModule : IEnvironmentModule, ISessionCover
{
    public const string ModuleId = "session-backdrop";

    private const int CurrentPayloadVersion = 1;
    private const string LogArea = "backdrop";

    private readonly ISessionBackdrop _backdrop;
    private readonly IFeatureFlags _flags;
    private readonly IDiagnosticLog _log;
    private bool _shown;
    private bool _uncovered;

    public SessionBackdropModule(ISessionBackdrop backdrop, IFeatureFlags flags, IDiagnosticLog log)
    {
        _backdrop = backdrop;
        _flags = flags;
        _log = log;
    }

    public string Id => ModuleId;

    public int Order => 9; // After the taskbar (8): reverted first.

    /// <summary>The window goes away with the app: after a crash or a restart there is nothing to put back.</summary>
    public bool SurvivesReboot => false;

    public Task<ModuleSnapshot> CaptureAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new ModuleSnapshot { PayloadVersion = CurrentPayloadVersion });

    public async Task<ApplyOutcome> ApplyAsync(DesiredEnvironment desired, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(desired);

        // Only for the Playnite stream (PV14): in Desktop the person needs the icons.
        if (!_flags.IsEnabled(FeatureCatalog.SessionBackdropKey) || !desired.GatedApp)
        {
            return ApplyOutcome.NothingToDo();
        }

        // A change in the middle of the stream applies every module again: in the desktop mode the window stays down.
        if (_uncovered)
        {
            return ApplyOutcome.Changed();
        }

        await _backdrop.ShowAsync(cancellationToken).ConfigureAwait(false);
        _shown = true;
        _log.Write(DiagnosticLevel.Info, LogArea, DiagnosticEvents.BackdropChanged, "backdrop: shown for the session");
        return ApplyOutcome.Changed();
    }

    public async Task UncoverAsync(CancellationToken cancellationToken)
    {
        if (_shown)
        {
            _uncovered = true;
            _ = await _backdrop.HideAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task CoverAsync(CancellationToken cancellationToken)
    {
        if (_uncovered)
        {
            _uncovered = false;
            await _backdrop.ShowAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Always takes the window down, whatever the snapshot or the switch says now: the snapshot holds nothing it
    /// needs.</summary>
    public async Task<RevertOutcome> RevertAsync(ModuleSnapshot snapshot, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        _shown = false;
        _uncovered = false;
        if (await _backdrop.HideAsync(cancellationToken).ConfigureAwait(false))
        {
            _log.Write(DiagnosticLevel.Info, LogArea, DiagnosticEvents.BackdropChanged, "backdrop: taken down");
        }

        return RevertOutcome.Success();
    }
}

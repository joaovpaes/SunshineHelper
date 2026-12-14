using System.Text.Json.Nodes;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Launcher;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Playnite;

/// <summary>The mark the launch-wait gate leaves when it closes desktop Playnite.</summary>
public sealed record PlayniteDesktopMark(string Program, bool FromThisBoot);

/// <summary>The gate's mark and the two Playnite programs, as the app needs them at the end of a session.</summary>
public interface IPlayniteDesktop
{
    /// <summary>Null when there is no mark, or it cannot be read.</summary>
    PlayniteDesktopMark? ReadMark();

    void DeleteMark();

    bool DesktopRunning();

    bool FullscreenRunning();

    /// <summary>Starts desktop Playnite as the person would. Null on success, or an exception's type name.</summary>
    string? Start(string program);
}

/// <summary>
/// Opens desktop Playnite again at the end of the stream when the launch-wait gate closed it
/// (P2; addendum 10 of docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md). The gate records the change,
/// because it runs after the session has been applied; this module only puts it back.
/// </summary>
public sealed class PlayniteDesktopModule(IPlayniteDesktop desktop, IFeatureFlags flags, IDiagnosticLog log) : IEnvironmentModule
{
    public const string ModuleId = "playnite-desktop";

    private const int CurrentPayloadVersion = 1;
    private const string Area = "playnite";

    public string Id => ModuleId;

    public int Order => 0; // Reverted last: Playnite opens with the screen and the audio already back.

    /// <summary>A restart of the PC closes every program anyway.</summary>
    public bool SurvivesReboot => false;

    public Task<ModuleSnapshot> CaptureAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new ModuleSnapshot { PayloadVersion = CurrentPayloadVersion, Payload = new JsonObject() });

    public Task<ApplyOutcome> ApplyAsync(DesiredEnvironment desired, CancellationToken cancellationToken) =>
        Task.FromResult(flags.IsEnabled(FeatureCatalog.RestartDesktopPlayniteKey) ? ApplyOutcome.Changed() : ApplyOutcome.NothingToDo());

    public Task<RevertOutcome> RevertAsync(ModuleSnapshot snapshot, CancellationToken cancellationToken) =>
        Task.FromResult(ReopenIfMarked());

    /// <summary>Also called on "Quit" after a disconnect: the disconnect reverted the session with fullscreen
    /// Playnite still open, so only now can desktop Playnite come back. Does nothing without a mark.
    /// Never fails: a Playnite that does not open must not keep the snapshot and block the next session.</summary>
    public RevertOutcome ReopenIfMarked()
    {
        PlayniteDesktopMark? mark = desktop.ReadMark();
        PlayniteReopenDecision decision = PlayniteReopenRule.Decide(
            mark is not null, mark?.FromThisBoot ?? false, desktop.DesktopRunning(), desktop.FullscreenRunning());

        if (decision == PlayniteReopenDecision.NoMark)
        {
            return RevertOutcome.Success();
        }

        string? failure = decision == PlayniteReopenDecision.Reopen ? desktop.Start(mark!.Program) : null;
        if (decision != PlayniteReopenDecision.KeepForLater)
        {
            desktop.DeleteMark();
        }

        if (failure is not null)
        {
            log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.PlayniteDesktopReopen, $"could not reopen desktop Playnite ({failure})");
            return RevertOutcome.SucceededWithWarning("Não foi possível reabrir o Playnite em modo janela.");
        }

        log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.PlayniteDesktopReopen, $"desktop Playnite closed by the gate: {decision}");
        return RevertOutcome.Success();
    }
}

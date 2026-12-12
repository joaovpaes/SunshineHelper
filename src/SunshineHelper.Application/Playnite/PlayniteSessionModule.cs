using System.Text.Json.Nodes;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Playnite;

/// <summary>The request file <c>playnite-session.json</c>: present while the stream session is on (E12c).</summary>
public interface IPlayniteSessionRequest
{
    /// <summary>Writes the file. False when it could not be written.</summary>
    bool Write();

    /// <summary>Deletes the file. False when it is still there.</summary>
    bool Delete();
}

/// <summary>
/// Asks the Playnite extension for its session options while the stream is on (E12c; ADR 0034 table; ADR 0035,
/// addendum E12c): Apply writes <c>playnite-session.json</c>, Revert deletes it. The extension keeps the person's own
/// values in its backup and puts them back when the file is gone, at the latest when Playnite opens again, so a crash
/// of the app or of Playnite still ends with the person's options (P2).
/// </summary>
public sealed class PlayniteSessionModule : IEnvironmentModule
{
    public const string ModuleId = "playnite-session";

    private const int CurrentPayloadVersion = 1;

    private readonly IPlayniteSessionRequest _request;
    private readonly IFeatureFlags _flags;

    public PlayniteSessionModule(IPlayniteSessionRequest request, IFeatureFlags flags)
    {
        _request = request;
        _flags = flags;
    }

    public string Id => ModuleId;

    public int Order => 6; // After the Playnite audio (5): reverted first.

    /// <summary>Playnite keeps its options across a restart until the extension puts them back.</summary>
    public bool SurvivesReboot => true;

    public Task<ModuleSnapshot> CaptureAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new ModuleSnapshot { PayloadVersion = CurrentPayloadVersion, Payload = new JsonObject() });

    public Task<ApplyOutcome> ApplyAsync(DesiredEnvironment desired, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(desired);

        if (!_flags.IsEnabled(FeatureCatalog.PlayniteSessionSettingsKey))
        {
            return Task.FromResult(ApplyOutcome.NothingToDo());
        }

        return Task.FromResult(_request.Write()
            ? ApplyOutcome.Changed()
            : ApplyOutcome.Failed("Não foi possível pedir à extensão do Playnite os ajustes da sessão."));
    }

    /// <summary>Deletes the request with the switch off too: a file left by an older session must go.</summary>
    public Task<RevertOutcome> RevertAsync(ModuleSnapshot snapshot, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (snapshot.PayloadVersion != CurrentPayloadVersion)
        {
            _request.Delete();
            return Task.FromResult(RevertOutcome.SucceededWithWarning(
                $"O snapshot dos ajustes do Playnite foi gravado numa versão ({snapshot.PayloadVersion}) que esta versão do app "
                + "não lê; o pedido à extensão foi apagado mesmo assim."));
        }

        return Task.FromResult(_request.Delete()
            ? RevertOutcome.Success()
            : RevertOutcome.Failed("Não foi possível apagar o pedido de ajustes do Playnite (playnite-session.json)."));
    }
}

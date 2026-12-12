using System.Globalization;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Domain.Features;

namespace SunshineHelper.Application.Playnite;

/// <summary>What became of a "Restore the PC" request from Playnite's menu.</summary>
public enum PlayniteRescueResult
{
    /// <summary>There was no request.</summary>
    None,

    /// <summary>The request was dropped without doing anything: the switch is off, or it was too old or from the future.</summary>
    Ignored,

    /// <summary>The PC went back to how it was before the stream.</summary>
    Restored,

    /// <summary>The restore ran and did not finish.</summary>
    Failed,
}

/// <summary>The request file <c>playnite-rescue.json</c> the Playnite extension drops when the person picks "Restore the
/// PC" in Playnite's menu (E12d).</summary>
public interface IPlayniteRescueRequest
{
    /// <summary>Reads the request and deletes the file. Null when there is none (or it is not readable): then nothing
    /// happens. The value is when the extension wrote it.</summary>
    DateTimeOffset? Take();

    /// <summary>Calls <paramref name="changed"/> by a file system event when the file appears; never by polling.</summary>
    IDisposable Watch(Action changed);
}

/// <summary>
/// Playnite's menu item "Restore the PC" (E12d, docs/adr/0035-extensao-do-playnite-em-csharp.md, addendum E12d). The
/// extension only drops a file; this runs the app's own "Restore now" (the screen, HDR, FPS cap and Playnite options go back
/// through the snapshot, P2), so the extension gets no new power. Nothing happens with the app closed: a request that
/// waited for it is dropped, never run late (P4).
/// </summary>
public sealed class PlayniteRescueService
{
    /// <summary>A request older than this is stale: the app was closed when it was made.</summary>
    public static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(2);

    /// <summary>Tolerated clock difference for a request dated ahead of the app.</summary>
    public static readonly TimeSpan MaxAhead = TimeSpan.FromMinutes(1);

    private readonly IPlayniteRescueRequest _request;
    private readonly IFeatureFlags _flags;
    private readonly TimeProvider _time;
    private readonly IDiagnosticLog _log;
    private readonly Func<CancellationToken, Task<bool>> _restore;
    private readonly Action<PlayniteRescueResult> _report;

    public PlayniteRescueService(
        IPlayniteRescueRequest request,
        IFeatureFlags flags,
        TimeProvider time,
        IDiagnosticLog log,
        Func<CancellationToken, Task<bool>> restore,
        Action<PlayniteRescueResult> report)
    {
        _request = request;
        _flags = flags;
        _time = time;
        _log = log;
        _restore = restore;
        _report = report;
    }

    public async Task<PlayniteRescueResult> HandleAsync(CancellationToken cancellationToken)
    {
        DateTimeOffset? at = _request.Take();
        if (at is null)
        {
            return PlayniteRescueResult.None;
        }

        TimeSpan age = _time.GetUtcNow() - at.Value;
        if (!_flags.IsEnabled(FeatureCatalog.PlayniteRescueMenuKey) || age > MaxAge || -age > MaxAhead)
        {
            _log.Write(
                DiagnosticLevel.Info,
                "playnite",
                DiagnosticEvents.PlayniteRescueIgnored,
                string.Create(CultureInfo.InvariantCulture, $"Playnite menu restore request dropped (switch on: {_flags.IsEnabled(FeatureCatalog.PlayniteRescueMenuKey)}, age {age.TotalSeconds:0} s)."));
            return PlayniteRescueResult.Ignored;
        }

        _log.Write(DiagnosticLevel.Info, "playnite", DiagnosticEvents.PlayniteRescueRequested, "Restore asked from Playnite's menu.");
        bool ok = await _restore(cancellationToken).ConfigureAwait(false);
        PlayniteRescueResult result = ok ? PlayniteRescueResult.Restored : PlayniteRescueResult.Failed;
        _report(result);
        return result;
    }
}

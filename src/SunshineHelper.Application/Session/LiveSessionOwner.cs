using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Session;

/// <summary>
/// The only one that changes what the app knows about the stream in progress and its game
/// (docs/adr/0069-um-so-dono-do-estado-da-sessao.md). Whoever hears of an event notes it here and reads from here in the same
/// call, instead of keeping its own copy. Safe from any thread.
/// </summary>
/// <remarks>It never calls anyone back: closing a game waits, stopped, for the curtain, and a call in the other direction could
/// lock both. Each part reads when its own event arrives.</remarks>
public sealed class LiveSessionOwner
{
    private const string Area = "session";

    private readonly Lock _gate = new();
    private readonly IDiagnosticLog _log;
    private volatile LiveSession _current = LiveSession.Empty;

    public LiveSessionOwner(IDiagnosticLog log)
    {
        ArgumentNullException.ThrowIfNull(log);

        _log = log;
    }

    /// <summary>What is known now. The record never changes; the next event puts another one in its place.</summary>
    public LiveSession Current => _current;

    /// <inheritdoc cref="LiveSessionRule.StreamStarting"/>
    public void StreamStarting(string device, string profile) =>
        Change("stream starting", known => LiveSessionRule.StreamStarting(known, device, profile));

    /// <inheritdoc cref="LiveSessionRule.ProfileApplied"/>
    public void ProfileApplied() => Change("profile applied", LiveSessionRule.ProfileApplied);

    /// <inheritdoc cref="LiveSessionRule.StreamEnded"/>
    public void StreamEnded() => Change("stream ended", LiveSessionRule.StreamEnded);

    /// <inheritdoc cref="LiveSessionRule.PlayniteAnswered"/>
    public void PlayniteAnswered(bool gameOpen) =>
        Change("Playnite answered", known => LiveSessionRule.PlayniteAnswered(known, gameOpen));

    /// <inheritdoc cref="LiveSessionRule.GameStarting"/>
    public void GameStarting(string name, string source, string folder, string coverPath) =>
        Change("game starting", known => LiveSessionRule.GameStarting(known, name, source, folder, coverPath));

    /// <inheritdoc cref="LiveSessionRule.StartCancelled"/>
    public void StartCancelled() => Change("start cancelled", LiveSessionRule.StartCancelled);

    /// <inheritdoc cref="LiveSessionRule.GameStopped"/>
    public void GameStopped(DateTimeOffset at) => Change("game stopped", known => LiveSessionRule.GameStopped(known, at));

    /// <inheritdoc cref="LiveSessionRule.GameNamed"/>
    public void GameNamed(string? name) => Change("game named", known => LiveSessionRule.GameNamed(known, name));

    /// <summary>The line is written inside the lock, so the log tells the changes in the order they happened.</summary>
    private void Change(string what, Func<LiveSession, LiveSession> rule)
    {
        lock (_gate)
        {
            LiveSession next = rule(_current);
            if (next == _current)
            {
                return;
            }

            _current = next;
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.LiveSessionChanged, what + ": " + Describe(next));
        }
    }

    /// <summary>What is known, never the value: a name, a store or a path stays out of the log (P11).</summary>
    private static string Describe(LiveSession known)
    {
        string stream = known.Stream is not { } on ? "off" : on.Applied ? "applied" : "applying";
        string game = known.Game.Name is null ? "unknown" : "named";
        string folder = known.Game.Folder is null ? "unknown" : "known";
        string playnite = known.Game.FollowedByPlaynite switch { true => "yes", false => "no", null => "unknown" };
        return $"stream={stream}; game={game}; folder={folder}; in-playnite={playnite}";
    }
}

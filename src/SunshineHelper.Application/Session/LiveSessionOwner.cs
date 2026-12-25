using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;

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
    public void StreamStarting(string device, string profile, bool curtain) =>
        Change("stream starting", known => LiveSessionRule.StreamStarting(known, device, profile, curtain));

    /// <inheritdoc cref="LiveSessionRule.ProfileApplied"/>
    public void ProfileApplied() => Change("profile applied", LiveSessionRule.ProfileApplied);

    /// <inheritdoc cref="LiveSessionRule.StreamEnded"/>
    public void StreamEnded() => Change("stream ended", LiveSessionRule.StreamEnded);

    /// <inheritdoc cref="LiveSessionRule.PlayniteAnswered"/>
    public void PlayniteAnswered(bool gameOpen) =>
        Change("Playnite answered", known => LiveSessionRule.PlayniteAnswered(known, gameOpen));

    /// <inheritdoc cref="LiveSessionRule.GameStillOpen"/>
    public void GameStillOpen(string name, string source, string folder, string coverPath) =>
        Change("game still open", known => LiveSessionRule.GameStillOpen(known, name, source, folder, coverPath));

    /// <inheritdoc cref="LiveSessionRule.GameStarting"/>
    public void GameStarting(string name, string source, string folder, string coverPath) =>
        Change("game starting", known => LiveSessionRule.GameStarting(known, name, source, folder, coverPath));

    /// <inheritdoc cref="LiveSessionRule.StartCancelled"/>
    public void StartCancelled() => Change("start cancelled", LiveSessionRule.StartCancelled);

    /// <inheritdoc cref="LiveSessionRule.GameStopped"/>
    public void GameStopped(DateTimeOffset at) => Change("game stopped", known => LiveSessionRule.GameStopped(known, at));

    /// <inheritdoc cref="LiveSessionRule.GameNamed"/>
    public void GameNamed(string? name) => Change("game named", known => LiveSessionRule.GameNamed(known, name));

    /// <inheritdoc cref="LiveSessionRule.GameOnScreen"/>
    public void GameOnScreen(ProcessIdentity process, nint window) =>
        Change("game on screen", known => LiveSessionRule.GameOnScreen(known, process, window));

    /// <inheritdoc cref="LiveSessionRule.GameUnwatched"/>
    public void GameUnwatched() => Change("game no longer watched", LiveSessionRule.GameUnwatched);

    /// <inheritdoc cref="LiveSessionRule.GameWindowGone"/>
    public void GameWindowGone(DateTimeOffset at) => Change("game window gone", known => LiveSessionRule.GameWindowGone(known, at));

    /// <inheritdoc cref="LiveSessionRule.GameClosing"/>
    public void GameClosing(string? name) => Change("game closing", known => LiveSessionRule.GameClosing(known, name));

    /// <inheritdoc cref="LiveSessionRule.CloseRequested"/>
    public void CloseRequested(ProcessIdentity process, DateTimeOffset at) =>
        Change("close requested", known => LiveSessionRule.CloseRequested(known, process, at));

    /// <inheritdoc cref="LiveSessionRule.GameLeaving"/>
    public void GameLeaving(ProcessIdentity process, DateTimeOffset? goneAt) =>
        Change("game leaving", known => LiveSessionRule.GameLeaving(known, process, goneAt));

    /// <inheritdoc cref="LiveSessionRule.GameAskedAbout"/>
    public void GameAskedAbout(ProcessIdentity process, LiveGameQuestion? question) =>
        Change("game asked about", known => LiveSessionRule.GameAskedAbout(known, process, question));

    /// <inheritdoc cref="LiveSessionRule.PlayniteLeft"/>
    public void PlayniteLeft() => Change("Playnite left", LiveSessionRule.PlayniteLeft);

    /// <inheritdoc cref="LiveSessionRule.EndingReached"/>
    public void EndingReached(EndSessionStage stage) => Change("ending the session", known => LiveSessionRule.EndingReached(known, stage));

    /// <inheritdoc cref="LiveSessionRule.EndingHeldBy"/>
    public void EndingHeldBy(LiveHolder? holder) => Change("stream held", known => LiveSessionRule.EndingHeldBy(known, holder));

    /// <inheritdoc cref="LiveSessionRule.EndingAsksAbout"/>
    public void EndingAsksAbout(LiveHolder holder) => Change("stream held by fewer", known => LiveSessionRule.EndingAsksAbout(known, holder));

    /// <inheritdoc cref="LiveSessionRule.EndingAnswered"/>
    public void EndingAnswered() => Change("stream held, answered", LiveSessionRule.EndingAnswered);

    /// <inheritdoc cref="LiveSessionRule.EndingFinished"/>
    public void EndingFinished(bool ended) => Change("ending finished", known => LiveSessionRule.EndingFinished(known, ended));

    /// <inheritdoc cref="LiveSessionRule.StoreInFront"/>
    public void StoreInFront(CurtainLauncher launcher, nint window) =>
        Change("store in front", known => LiveSessionRule.StoreInFront(known, launcher, window));

    /// <inheritdoc cref="LiveSessionRule.StoreHidden"/>
    public void StoreHidden(CurtainLauncher launcher, nint window) =>
        Change("store hidden", known => LiveSessionRule.StoreHidden(known, launcher, window));

    /// <inheritdoc cref="LiveSessionRule.StoreLeftFront"/>
    public void StoreLeftFront() => Change("store left the front", LiveSessionRule.StoreLeftFront);

    /// <inheritdoc cref="LiveSessionRule.DesktopOpened"/>
    public void DesktopOpened() => Change("desktop mode opened", LiveSessionRule.DesktopOpened);

    /// <inheritdoc cref="LiveSessionRule.DesktopClosed"/>
    public void DesktopClosed() => Change("desktop mode closed", LiveSessionRule.DesktopClosed);

    /// <inheritdoc cref="LiveSessionRule.ScreenChanged"/>
    public void ScreenChanged(LiveScreens screen, bool shown) =>
        Change("screen changed", known => LiveSessionRule.ScreenChanged(known, screen, shown));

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
        string window = known.Game.Window switch { null => "unknown", { GoneAt: null } => "watched", _ => "gone" };
        string close = known.Game.CloseRequest switch { null => "no", { Question: not null } => "asking", { GoneAt: null } => "requested", _ => "without-window" };
        string held = known.Ending?.HeldBy switch { null => string.Empty, { Question: not null } => "(asking)", _ => "(held)" };
        string ending = known.Ending is { } end ? end.Stage + held : "no";
        string store = known.Store?.Place switch { LiveStorePlace.InFront => "in-front", LiveStorePlace.Hidden => "hidden", _ => "unknown" };
        return $"stream={stream}; game={game}; folder={folder}; in-playnite={playnite}; window={window}; close={close}; ending={ending}; store={store}; screen={known.Screens}{(known.Desktop ? "; desktop" : string.Empty)}";
    }
}

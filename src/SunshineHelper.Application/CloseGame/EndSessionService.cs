using System.Globalization;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.CloseGame;

/// <summary>What ending the session needs from Playnite and from the launch-wait gate.</summary>
public interface IEndSessionPlaynite
{
    /// <summary>Whether the gate (<c>SunshineHelper.LaunchWait</c>) runs in this Windows session: only then does
    /// closing Playnite end the stream.</summary>
    bool GateRunning();

    /// <summary>Whether any Playnite, fullscreen or desktop, runs in this Windows session.</summary>
    bool PlayniteRunning();

    /// <summary>Asks Playnite to quit by its own <c>--shutdown</c> option. Null on success, or an exception's type
    /// name (the message would carry the path, which holds the user's name).</summary>
    string? RequestShutdown();

    /// <summary>Tells the gate that Playnite is closed, so it lets go of the stream at once instead of waiting to be sure
    /// (addendum 12 of ADR 0062). False when no gate is listening: it then finds out by itself.</summary>
    bool ReleaseGate();
}

/// <summary>How "End session" went.</summary>
public enum EndSessionResult
{
    /// <summary>Playnite closed: the gate and Sunshine end the stream. When something the app could not close still holds it, the
    /// curtain is the one that says so (CE3).</summary>
    Ended,

    /// <summary>The game did not close; the stream goes on.</summary>
    GameStillOpen,

    /// <summary>The game did not close and the person chose to see it (CE1); the stream goes on.</summary>
    GameKept,

    /// <summary>The game runs as administrator and could not be asked; the stream goes on.</summary>
    GameNeedsAdministrator,

    /// <summary>More than one program could be the game; the stream goes on.</summary>
    AmbiguousGame,

    /// <summary>Playnite did not close; the stream goes on.</summary>
    PlayniteStillOpen,

    /// <summary>Playnite closed, and the person chose to see what is still open instead of ending it (CE3); the stream goes on until
    /// that closes.</summary>
    StreamKept,

    /// <summary>There is no gate, so closing Playnite would not end the stream; nothing was closed.</summary>
    NoGate,

    /// <summary>The stream ended, or another one began, meanwhile; nothing more was closed.</summary>
    NoSession,

    /// <summary>A previous request is still running.</summary>
    Busy,
}

public sealed record EndSessionOutcome(EndSessionResult Result, string? ProcessName = null);

/// <summary>
/// "End session" on the overlay's home screen (I43a, docs/adr/0068-encerrar-sessao-pelo-overlay.md): asks the game to
/// close, then Playnite, and the launch-wait gate ends the stream. Never ends Playnite by force, nor a game that still has a window without asking (<see cref="LeavingGameWait"/>), and undoes nothing by
/// itself: the normal end of the stream does it. A person who leaves by Playnite's own menu ends up here too, for what Playnite opened
/// (<see cref="FollowPlayniteAsync"/>).
/// </summary>
public sealed class EndSessionService(
    QuitGameCloser games,
    IEndSessionPlaynite playnite,
    IPlayniteGameReader playniteGame,
    SessionStatusReader status,
    TimeProvider time,
    Func<TimeSpan, CancellationToken, Task> delay,
    IDiagnosticLog log,
    StreamLeftovers? leftovers = null)
{
    private const string Area = "endSession";

    /// <summary>How long the game has to close after it was asked.</summary>
    public static TimeSpan GameTimeout { get; } = TimeSpan.FromSeconds(15);

    /// <summary>The same, in all, for a game whose window is already gone: it has nothing left to ask.</summary>
    public static TimeSpan GameLeavingTimeout { get; } = TimeSpan.FromSeconds(45);

    /// <summary>How long Playnite has to record the end of the game, so the play time is not lost.</summary>
    public static TimeSpan RecordTimeout { get; } = TimeSpan.FromSeconds(5);

    /// <summary>How long Playnite has to quit; it is never killed.</summary>
    public static TimeSpan PlayniteTimeout { get; } = TimeSpan.FromSeconds(15);

    private static readonly TimeSpan _reading = TimeSpan.FromMilliseconds(250);

    private int _busy;

    /// <summary>Raised on the caller's thread before each stage starts; the service waits for the handlers, so the
    /// curtain is up before anything closes.</summary>
    public event Action<EndSessionStage>? StageChanged;

    /// <summary>Raised once per request that ran, whatever the end.</summary>
    public event Action<EndSessionResult>? Finished;

    /// <summary>The person answered about what keeps the stream open (CE3).</summary>
    public void AnswerAboutLeftovers(GameAnswer answer) => leftovers?.Answer(answer);

    /// <summary>Whether ending the session can work now. Reads the process list: call it off the UI thread.</summary>
    public bool Available() => playnite.GateRunning();

    public async Task<EndSessionOutcome> EndAsync(CancellationToken cancellationToken)
    {
        if (Interlocked.CompareExchange(ref _busy, 1, 0) != 0)
        {
            return Stop(EndSessionResult.Busy);
        }

        // What an exception leaves behind: the stream goes on.
        EndSessionResult result = EndSessionResult.PlayniteStillOpen;
        try
        {
            EndSessionOutcome outcome = await RunAsync(cancellationToken).ConfigureAwait(false);
            result = outcome.Result;
            return outcome;
        }
        finally
        {
            Volatile.Write(ref _busy, 0);
            Finished?.Invoke(result);
        }
    }

    /// <summary>The person left by Playnite's own menu, and the gate says that something opened in the stream is still there: it is closed
    /// as after "End session", unless a game is open (item 7 of addendum CE3). When there is nothing to do the gate leaves at once and
    /// nobody hears of it.</summary>
    public async Task FollowPlayniteAsync(CancellationToken cancellationToken)
    {
        // Taken: "End session" is the one that closes Playnite, and it talks to the gate by itself.
        if (Interlocked.CompareExchange(ref _busy, 1, 0) != 0)
        {
            return;
        }

        EndSessionResult? result = null;
        try
        {
            if (!playnite.GateRunning())
            {
                return;
            }

            if (leftovers is not { On: true } || await LeavesOpenAsync(leftovers, cancellationToken).ConfigureAwait(false))
            {
                playnite.ReleaseGate();
                return;
            }

            // What an exception leaves behind, as in "End session".
            result = EndSessionResult.PlayniteStillOpen;
            StageChanged?.Invoke(EndSessionStage.ClosingPlaynite);
            result = (await CloseLeftoversAsync("the person left by Playnite", cancellationToken).ConfigureAwait(false)).Result;
        }
        finally
        {
            Volatile.Write(ref _busy, 0);
            if (result is { } ended)
            {
                Finished?.Invoke(ended);
            }
        }
    }

    /// <summary>Whether what Playnite left behind is not to be closed; the log says why.</summary>
    private async Task<bool> LeavesOpenAsync(StreamLeftovers left, CancellationToken cancellationToken)
    {
        string? why = playnite.PlayniteRunning() ? "Playnite is open again"
            : (await status.ReadAsync(cancellationToken).ConfigureAwait(false)).Kind != SessionStatusKind.Active ? "there is no stream"
            : left.GameOpen || games.GameOpen ? "a game is open"
            : null;
        if (why is not null)
        {
            log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.StreamHeld, "the person left by Playnite, and nothing was closed: " + why);
        }

        return why is not null;
    }

    private async Task<EndSessionOutcome> RunAsync(CancellationToken cancellationToken)
    {
        if (!playnite.GateRunning())
        {
            return Stop(EndSessionResult.NoGate);
        }

        SessionStatus session = await status.ReadAsync(cancellationToken).ConfigureAwait(false);
        if (session.Kind != SessionStatusKind.Active || session.Since is not { } startedAt)
        {
            return Stop(EndSessionResult.NoSession);
        }

        QuitChoice choice = games.Examine(startedAt);
        switch (choice.Reason)
        {
            case QuitChoiceReason.Ambiguous:
                return Stop(EndSessionResult.AmbiguousGame);
            case QuitChoiceReason.NoWindow:
                return Stop(EndSessionResult.GameStillOpen, choice.ProcessName);
        }

        if (choice.Game is { } game)
        {
            StageChanged?.Invoke(EndSessionStage.ClosingGame);
            QuitCloseResult closed = await games.CloseAsync(game, GameTimeout, cancellationToken, GameLeavingTimeout).ConfigureAwait(false);
            if (closed != QuitCloseResult.Closed)
            {
                return Stop(
                    closed switch
                    {
                        QuitCloseResult.AdministratorRefused => EndSessionResult.GameNeedsAdministrator,
                        QuitCloseResult.Kept => EndSessionResult.GameKept,
                        _ => EndSessionResult.GameStillOpen,
                    },
                    game.Process.Name);
            }

            bool recorded = await WaitAsync(() => !playniteGame.GameIsOpen(), RecordTimeout, cancellationToken).ConfigureAwait(false);
            log.Write(
                recorded ? DiagnosticLevel.Info : DiagnosticLevel.Warning,
                Area,
                DiagnosticEvents.EndSessionGame,
                recorded ? "Playnite recorded the end of the game" : "Playnite did not record the end of the game in time; going on");
        }

        // The wait may have been long: the person may have left by Moonlight, and then Playnite is not ours to close.
        SessionStatus now = await status.ReadAsync(cancellationToken).ConfigureAwait(false);
        if (now.Kind != SessionStatusKind.Active || now.SessionId != session.SessionId)
        {
            return Stop(EndSessionResult.NoSession);
        }

        return await ClosePlayniteAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task<EndSessionOutcome> ClosePlayniteAsync(CancellationToken cancellationToken)
    {
        StageChanged?.Invoke(EndSessionStage.ClosingPlaynite);
        long asked = time.GetTimestamp();
        if (playnite.PlayniteRunning())
        {
            if (playnite.RequestShutdown() is { } failure)
            {
                log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.EndSessionStopped, $"the shutdown request to Playnite failed ({failure})");
                return Stop(EndSessionResult.PlayniteStillOpen);
            }

            if (!await WaitAsync(() => !playnite.PlayniteRunning(), PlayniteTimeout, cancellationToken).ConfigureAwait(false))
            {
                return Stop(EndSessionResult.PlayniteStillOpen);
            }
        }

        int ms = (int)time.GetElapsedTime(asked).TotalMilliseconds;
        return await CloseLeftoversAsync(string.Create(CultureInfo.InvariantCulture, $"Playnite closed in {ms} ms"), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>What Playnite opened would keep the stream going (CE3). The gate stays for that: only it can say who is left.</summary>
    /// <param name="closed">How Playnite closed, for the log.</param>
    /// <param name="cancellationToken">Leaves what is open as it is.</param>
    private async Task<EndSessionOutcome> CloseLeftoversAsync(string closed, CancellationToken cancellationToken)
    {
        StreamLeftoversResult? left = leftovers is { On: true }
            ? await leftovers.CloseAsync(() => StageChanged?.Invoke(EndSessionStage.ClosingLeftovers), cancellationToken).ConfigureAwait(false)
            : null;
        string gate = left switch
        {
            null => ReleaseGate(),
            StreamLeftoversResult.Gone => "nobody holds the stream and the gate left",
            _ => ReleaseGate() + "; what was left: " + left,
        };
        log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.EndSessionDone, closed + "; " + gate);
        if (left == StreamLeftoversResult.Kept)
        {
            return new EndSessionOutcome(EndSessionResult.StreamKept);
        }

        StageChanged?.Invoke(EndSessionStage.EndingStream);
        return new EndSessionOutcome(EndSessionResult.Ended);
    }

    private string ReleaseGate() => playnite.ReleaseGate() ? "the gate was told" : "the gate was not told and waits by itself";

    /// <summary>True as soon as <paramref name="done"/> holds; false when <paramref name="limit"/> passes first.</summary>
    private async Task<bool> WaitAsync(Func<bool> done, TimeSpan limit, CancellationToken cancellationToken)
    {
        long started = time.GetTimestamp();
        while (!done())
        {
            if (time.GetElapsedTime(started) >= limit)
            {
                return false;
            }

            await delay(_reading, cancellationToken).ConfigureAwait(false);
        }

        return true;
    }

    private EndSessionOutcome Stop(EndSessionResult result, string? processName = null)
    {
        string which = processName is null ? string.Empty : $" ('{processName}')";
        log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.EndSessionStopped, $"stopped: {result}{which}; nothing was ended by force");
        return new EndSessionOutcome(result, processName);
    }
}

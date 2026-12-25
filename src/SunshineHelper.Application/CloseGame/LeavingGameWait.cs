using System.Globalization;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.CloseGame;

/// <summary>How the wait for a game that was asked to close ended.</summary>
public enum LeavingGameResult
{
    /// <summary>It left on its own.</summary>
    Left,

    /// <summary>It was stuck without a window, and the app ended it.</summary>
    Ended,

    /// <summary>It still has a window: the app leaves it alone.</summary>
    StillOpen,

    /// <summary>It still has a window and the person chose to end it: whoever waited does it.</summary>
    EndChosen,

    /// <summary>The person chose to leave it as it is.</summary>
    Kept,

    /// <summary>It is stuck, but could not be ended or is not ours to end; the reason is in the log.</summary>
    NotEnded,
}

/// <summary>What the person says about a game that does not leave, or about what keeps the stream open (CE3).</summary>
public enum GameAnswer
{
    /// <summary>End it now.</summary>
    End,

    /// <summary>Leave it as it is.</summary>
    Leave,
}

/// <summary>
/// Follows a game that was asked to close until it leaves, and ends it when <see cref="LeavingGameRule"/> says it is stuck (CE1,
/// addendum 14 of docs/adr/0016-fechar-jogo-pelo-controle.md). The combo, the overlay, "End session" and "Quit" in Moonlight all
/// wait here, so the rule is the same for the four. Behind the switch <c>closeGame.endStuck</c>.
/// </summary>
/// <remarks>Reads only while a game is leaving. Whoever calls already checked that the game may be closed; what can change
/// meanwhile (the process, its windows, the protected list, the switch) is checked again before ending it.</remarks>
public sealed class LeavingGameWait(
    IGameWindowController windows,
    IProcessController processes,
    IElevatedGameCloser elevatedCloser,
    IGameProcessSearch search,
    ICurrentSettingsProvider settings,
    LiveSessionOwner live,
    Func<ProcessIdentity?> frozen,
    TimeProvider time,
    IDiagnosticLog log)
{
    /// <summary>How often the windows of the game are looked at; its exit is noticed at once.</summary>
    public static readonly TimeSpan Reading = TimeSpan.FromSeconds(2);

    private const string Area = "closeGame";

    /// <summary>The last reading, for a game that is asked again while it is followed.</summary>
    private volatile LastReading? _last;

    /// <summary>The game the person is being asked about.</summary>
    private volatile Question? _question;

    public bool On => settings.Current.Features.IsEnabled(FeatureCatalog.EndStuckGameKey);

    /// <summary>The curtain is on screen, and it is where the person is asked.</summary>
    public bool CanAsk => On && live.Current.Screens.HasFlag(LiveScreens.Curtain);

    /// <summary>The game runs as administrator, as far as the search by folder tells: stuck without a window, it cannot be ended.</summary>
    public bool RunsAsAdministrator(ProcessIdentity process) =>
        live.Current.Game.Folder is { } folder && search.WindowedInFolder(folder).Any(found => found.Process == process && found.Elevated);

    /// <summary>The person answered <see cref="LiveCloseRequest.Question"/>. One about a game nobody asks
    /// about any more changes nothing.</summary>
    public void Answer(ProcessIdentity process, GameAnswer answer)
    {
        if (_question is { } question && question.Process == process)
        {
            live.GameAskedAbout(process, question: null);
            question.Answer.TrySetResult(answer);
        }
    }

    /// <param name="process">The game, already asked to close (or without a window to ask).</param>
    /// <param name="elevated">It runs as administrator.</param>
    /// <param name="askedAt">When it was asked.</param>
    /// <param name="shownLimit">How long after that a game with a window is given up on, when the person cannot be asked.</param>
    /// <param name="askAfter">How long after that the person is asked about a game with a window, while
    /// <see cref="CanAsk"/>; null when nobody asks.</param>
    /// <param name="cancellationToken">Stops the wait and leaves the game as it is.</param>
    public Task<LeavingGameResult> RunAsync(
        ProcessIdentity process, bool elevated, DateTimeOffset askedAt, TimeSpan shownLimit, TimeSpan? askAfter, CancellationToken cancellationToken) =>
        FollowAsync(process, elevated, askedAt, shownLimit, askAfter, requested: true, cancellationToken);

    /// <summary>Follows a game whose window went without the app asking: the person left by its own menu. Stuck, it is only ended when
    /// the person says so; a window that comes back ends the wait at once, because the game goes on.</summary>
    /// <param name="process">The game, which does not run as administrator.</param>
    /// <param name="goneAt">When its window went.</param>
    /// <param name="cancellationToken">Stops the wait and leaves the game as it is.</param>
    public Task<LeavingGameResult> RunUnaskedAsync(ProcessIdentity process, DateTimeOffset goneAt, CancellationToken cancellationToken) =>
        FollowAsync(process, elevated: false, goneAt, shownLimit: TimeSpan.Zero, askAfter: null, requested: false, cancellationToken);

    private async Task<LeavingGameResult> FollowAsync(
        ProcessIdentity process,
        bool elevated,
        DateTimeOffset askedAt,
        TimeSpan shownLimit,
        TimeSpan? askAfter,
        bool requested,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(process);

        // Taken now: another game may start before this one leaves.
        string? folder = live.Current.Game.Folder;
        LeavingGame game = LeavingGameRule.Start(askedAt, _last is { } last && last.Process == process ? last.Game : null);
        LeavingGameResult? result = null;
        Question? question = null;
        try
        {
            while (result is null)
            {
                bool isFrozen = frozen() == process;
                bool canAsk = CanAsk;
                TimeSpan holds = canAsk && askAfter is not null ? LeavingGameRule.RequestHolds : shownLimit;
                LeavingGameStep step;
                (game, step) = LeavingGameRule.Read(game, time.GetUtcNow(), windows.HasShownWindow(process), isFrozen, holds, askAfter, requested);
                bool stuck = step == LeavingGameStep.End || (step == LeavingGameStep.Ask && game.GoneAt is not null && question is null);
                if (stuck && AnotherPartShows(process, folder, askedAt))
                {
                    // What shows is not this program: nothing to ask about it.
                    (game, step) = LeavingGameRule.Read(game, time.GetUtcNow(), hasWindow: true, isFrozen, holds);
                }

                _last = new LastReading(process, game);
                if (!isFrozen)
                {
                    live.GameLeaving(process, game.GoneAt);
                }

                question = Ask(process, question, step == LeavingGameStep.Ask && canAsk ? About(game) : null);
                TimeSpan limit = step is LeavingGameStep.Wait or LeavingGameStep.Ask ? Reading : TimeSpan.Zero;
                if (await ExitedAsync(process, elevated, limit, question, cancellationToken).ConfigureAwait(false))
                {
                    result = LeavingGameResult.Left;
                }
                else if (question is { Answer.Task: { IsCompleted: true } answer })
                {
                    bool end = await answer.ConfigureAwait(false) == GameAnswer.End;
                    result = !end ? LeavingGameResult.Kept
                        : question.About.About == GameQuestion.StillOpen ? LeavingGameResult.EndChosen
                        : windows.HasShownWindow(process) || AnotherPartShows(process, folder, askedAt) ? LeavingGameResult.StillOpen
                        : await EndAsync(process, elevated, "the person left it by its own menu and chose to end it", cancellationToken).ConfigureAwait(false);
                }
                else if (step == LeavingGameStep.StillOpen || !On)
                {
                    result = LeavingGameResult.StillOpen;
                }
                else if (step == LeavingGameStep.End)
                {
                    result = await EndAsync(process, elevated, "it was asked to close", cancellationToken).ConfigureAwait(false);
                }
            }
        }
        finally
        {
            Withdraw(question);
        }

        live.GameLeaving(process, goneAt: null);
        return result.Value;
    }

    private static LiveGameQuestion About(LeavingGame game) => game.GoneAt is { } gone
        ? new LiveGameQuestion(GameQuestion.Stuck, gone + LeavingGameRule.WithoutWindow + LeavingGameRule.AnswerWithin)
        : new LiveGameQuestion(GameQuestion.StillOpen, game.AskedAt + LeavingGameRule.RequestHolds);

    /// <summary>The question on screen after a reading that found something to ask, or did not (null). One already answered stays
    /// until the answer is read.</summary>
    private Question? Ask(ProcessIdentity process, Question? before, LiveGameQuestion? about)
    {
        if (about is not null ? before is not null : before is null or { Answer.Task.IsCompleted: true })
        {
            return before;
        }

        if (about is null)
        {
            Withdraw(before);
            return null;
        }

        var question = new Question(process, about, new TaskCompletionSource<GameAnswer>(TaskCreationOptions.RunContinuationsAsynchronously));
        _question = question;
        live.GameAskedAbout(process, about);
        return question;
    }

    /// <summary>A newer wait may be asking by now: its question stays.</summary>
    private void Withdraw(Question? question)
    {
        if (question is not null && Interlocked.CompareExchange(ref _question, null, question) == question)
        {
            live.GameAskedAbout(question.Process, question: null);
        }
    }

    /// <summary>Like the other one, and an answer ends the wait at once.</summary>
    private async Task<bool> ExitedAsync(ProcessIdentity process, bool elevated, TimeSpan limit, Question? question, CancellationToken cancellationToken)
    {
        if (question is null)
        {
            return await ExitedAsync(process, elevated, limit, cancellationToken).ConfigureAwait(false);
        }

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task<bool> exit = ExitedAsync(process, elevated, limit, stop.Token);
        if (await Task.WhenAny(exit, question.Answer.Task).ConfigureAwait(false) != exit)
        {
            await stop.CancelAsync().ConfigureAwait(false);
        }

        try
        {
            return await exit.ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }

    private async Task<bool> ExitedAsync(ProcessIdentity process, bool elevated, TimeSpan limit, CancellationToken cancellationToken)
    {
        DateTimeOffset until = time.GetUtcNow() + limit;
        bool exited = await (elevated
            ? elevatedCloser.WaitForExitAsync(process, limit, cancellationToken)
            : processes.WaitForExitAsync(process, limit, cancellationToken)).ConfigureAwait(false);

        // Windows may not let the app wait for this program (anti-cheat): the answer comes at once, and the readings keep their pace.
        TimeSpan early = until - time.GetUtcNow();
        if (!exited && early > TimeSpan.Zero)
        {
            await Task.Delay(early, time, cancellationToken).ConfigureAwait(false);
        }

        return exited;
    }

    /// <summary>Another program of the same game shows a window: the one without a window only started it (F-12), and the game goes
    /// on. A program that began after the request does not count: it is the same game opened again, or its error report.</summary>
    private bool AnotherPartShows(ProcessIdentity process, string? folder, DateTimeOffset askedAt)
    {
        LaunchedWindows started = windows.GetWindowedDescendants(process);
        IEnumerable<ProcessIdentity> shown = started.Windows.Concat(started.Elevated).Select(child => child.Process);
        if (folder is not null)
        {
            shown = shown.Concat(search.WindowedInFolder(folder).Where(found => found.Window != 0).Select(found => found.Process));
        }

        return started.NotInspectable > 0 || shown.Any(other => other != process && other.StartedAt <= askedAt);
    }

    /// <param name="process">The game.</param>
    /// <param name="elevated">It runs as administrator.</param>
    /// <param name="because">Why it is ended, for the log.</param>
    /// <param name="cancellationToken">Gives up on ending it.</param>
    private async Task<LeavingGameResult> EndAsync(ProcessIdentity process, bool elevated, string because, CancellationToken cancellationToken)
    {
        AppSettings current = settings.Current;
        string? why = elevated ? "it runs as administrator, and the scheduled task only ends a program with a window"
            : CloseGameProtection.CheckName(process.Name, current) != CloseGameProtectionReason.None ? "it is protected"
            : null;
        if (why is null)
        {
            // Read before: afterwards there is nothing to read.
            string layout = windows.DescribeWindowLayout(process) ?? "its windows could not be read";
            LaunchedWindows started = windows.GetWindowedDescendants(process);
            bool alone = started.Windows.Count + started.Elevated.Count + started.NotInspectable > 0;
            if (await GameEnding.EndAsync(windows, processes, process, current, log, alone, cancellationToken).ConfigureAwait(false))
            {
                string seconds = LeavingGameRule.WithoutWindow.TotalSeconds.ToString(CultureInfo.InvariantCulture);
                log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CloseStuckEnded, "ended '" + process.Name + "': " + because + "; it stayed " + seconds + " s without a window (" + layout + ")");
                return LeavingGameResult.Ended;
            }

            why = "Windows did not end it";
        }

        log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.CloseStuckLeft, "'" + process.Name + "' is stuck without a window and was not ended: " + why);
        return LeavingGameResult.NotEnded;
    }

    private sealed record LastReading(ProcessIdentity Process, LeavingGame Game);

    private sealed record Question(ProcessIdentity Process, LiveGameQuestion About, TaskCompletionSource<GameAnswer> Answer);
}

using System.Globalization;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.CloseGame;

/// <summary>What asking the game to close after "Quit" in Moonlight did.</summary>
public enum QuitCloseResult
{
    /// <summary>The game closed (or was already gone).</summary>
    Closed,

    /// <summary>The game is still open: it was only asked, never ended.</summary>
    StillOpen,

    /// <summary>The game runs as administrator and could not even be asked.</summary>
    AdministratorRefused,

    /// <summary>The game is still open because the person chose it (CE1).</summary>
    Kept,
}

/// <summary>Why <see cref="QuitGameCloser.Examine"/> chose a game or none.</summary>
public enum QuitChoiceReason
{
    /// <summary>There is a game to ask.</summary>
    Chosen,

    /// <summary>Playnite reports no game with a window.</summary>
    NoGame,

    /// <summary>More than one program could be the game.</summary>
    Ambiguous,

    /// <summary>It is protected, or was open before the stream: it stays open on purpose.</summary>
    StaysOpen,

    /// <summary>It runs, but has no window to ask.</summary>
    NoWindow,
}

/// <summary>The game to ask to close, or why there is none.</summary>
public sealed record QuitChoice(GameCandidate? Game, QuitChoiceReason Reason, string? ProcessName = null);

/// <summary>
/// Asks the game Playnite opened during the stream to close when the stream ends with "Quit" in
/// Moonlight, because Sunshine only ends the programs of its own app (Playnite) and a game started by
/// another launcher (Steam) stays open (addendum 9 of docs/adr/0016-fechar-jogo-pelo-controle.md,
/// ROADMAP M35). Always on since PV13f (2026-12-22).
/// </summary>
/// <remarks>
/// <para><b>Who.</b> <see cref="Choose"/> runs before the session is put back, while the launcher may
/// still be open: the game Playnite points at (<see cref="PauseTargetResolver"/>, the same path as the
/// pause), with every protection of the close-game combo, <em>including</em> "started during the
/// stream" (the pause skips that one; closing is worse).</para>
/// <para><b>How.</b> <see cref="StartClosing"/> asks it like clicking its X and waits up to
/// <see cref="CloseGameSettings.PoliteTimeoutMs"/>, off the channel's thread, so the end of the stream
/// never waits for the game. It never ends a game that still has a window, even with
/// <see cref="CloseGameSettings.ForceWithoutConfirm"/> on: nobody is in front of the screen to confirm. "End session" on the
/// overlay does have somebody there, and the curtain asks them (CE1).
/// One stuck without a window is ended by <see cref="LeavingGameWait"/> (CE1).</para>
/// </remarks>
public sealed class QuitGameCloser
{
    private const string Area = "closeGame";

    /// <summary>How long the app looks for an ended game that runs as administrator to be gone, like the combo does.</summary>
    private static readonly TimeSpan _elevatedEndCheck = TimeSpan.FromSeconds(3);

    private readonly PauseTargetResolver _resolver;
    private readonly IGameWindowController _windows;
    private readonly IProcessController _processes;
    private readonly IElevatedGameCloser _elevated;
    private readonly ICurrentSettingsProvider _settings;
    private readonly LiveSessionOwner _live;
    private readonly TimeProvider _time;
    private readonly IDiagnosticLog _log;
    private readonly LeavingGameWait? _leaving;

    public QuitGameCloser(
        PauseTargetResolver resolver,
        IGameWindowController windows,
        IProcessController processes,
        IElevatedGameCloser elevated,
        ICurrentSettingsProvider settings,
        LiveSessionOwner live,
        TimeProvider? timeProvider = null,
        IDiagnosticLog? log = null,
        LeavingGameWait? leaving = null)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(processes);
        ArgumentNullException.ThrowIfNull(elevated);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(live);

        _resolver = resolver;
        _windows = windows;
        _processes = processes;
        _elevated = elevated;
        _settings = settings;
        _live = live;
        _time = timeProvider ?? TimeProvider.System;
        _log = log ?? NullDiagnosticLog.Instance;
        _leaving = leaving;
    }

    /// <summary>The last close started by <see cref="StartClosing"/> (completed when none); for tests
    /// and for the log to be complete before the app exits.</summary>
    public Task<QuitCloseResult?> Running { get; private set; } = Task.FromResult<QuitCloseResult?>(null);

    /// <summary>Whether what Playnite said last still leads to a program that runs, whatever may be done to it. Closes nothing and
    /// writes nothing.</summary>
    public bool GameOpen => _resolver.Resolve(_settings.Current) is not null;

    /// <summary>The game to ask to close, or null (the reason goes to the log).</summary>
    /// <param name="streamStartedAt">When the stream began (<c>streamStartedAt ?? capturedAt</c>).</param>
    public GameCandidate? Choose(DateTimeOffset streamStartedAt) => Examine(streamStartedAt).Game;

    /// <summary>Like <see cref="Choose"/>, and says why when there is no game to ask.</summary>
    public QuitChoice Examine(DateTimeOffset streamStartedAt)
    {
        AppSettings settings = _settings.Current;
        PauseTargetResult? found = _resolver.Resolve(settings);
        if (found is null)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.QuitSkipped, "quit: Playnite reports no game with a window; nothing to close");
            return new QuitChoice(null, QuitChoiceReason.NoGame);
        }

        if (found.Game is not { } game)
        {
            bool ambiguous = found.Refused?.Result == PauseResult.AmbiguousTarget;
            string why = ambiguous
                ? "more than one program could be the game, and the app does not guess"
                : "the game is protected (" + (found.Refused?.Detail ?? "protected") + ")";
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.QuitSkipped, "quit: " + why + "; nothing was closed");
            return new QuitChoice(null, ambiguous ? QuitChoiceReason.Ambiguous : QuitChoiceReason.StaysOpen);
        }

        CloseGameProtectionReason reason = CloseGameProtection.Check(game.Process, streamStartedAt, settings);
        if (reason != CloseGameProtectionReason.None)
        {
            string why = reason == CloseGameProtectionReason.StartedBeforeSession
                ? "it was open before the stream began"
                : "it is protected";
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.QuitSkipped, "quit: '" + game.Process.Name + "' stays open (" + why + ")");
            return new QuitChoice(null, QuitChoiceReason.StaysOpen, game.Process.Name);
        }

        if (!game.Elevated && game.Window == 0 && _leaving is not { On: true })
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.QuitSkipped, "quit: '" + game.Process.Name + "' has no window to ask; nothing was closed");
            return new QuitChoice(null, QuitChoiceReason.NoWindow, game.Process.Name);
        }

        _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.QuitAsked, "quit: will ask '" + game.Process.Name + "' to close (source " + found.Source + ")");
        return new QuitChoice(game, QuitChoiceReason.Chosen, game.Process.Name);
    }

    /// <summary>Starts asking <paramref name="game"/> to close, off the caller's thread; a failure only
    /// goes to the log (<see cref="SafeFire"/>).</summary>
    public void StartClosing(GameCandidate game, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(game);

        Running = Task.Run<QuitCloseResult?>(async () => await CloseAsync(game, cancellationToken).ConfigureAwait(false), CancellationToken.None);
        Running.Observe(_log, Area, "asking the game to close after quit");
    }

    /// <summary>Asks <paramref name="game"/> to close and waits for it.</summary>
    public Task<QuitCloseResult> CloseAsync(GameCandidate game, CancellationToken cancellationToken) =>
        CloseAsync(game, TimeSpan.FromMilliseconds(_settings.Current.Controller.CloseGame.PoliteTimeoutMs), cancellationToken);

    /// <summary>Asks <paramref name="game"/> to close and waits up to <paramref name="timeout"/>. A game whose
    /// window is gone by then is on its way out and asks nothing: it gets up to <paramref name="leavingTimeout"/> in all
    /// (D-ENCERRAR-JOGO-DEMORADO: Khazan takes ~30 s).</summary>
    public async Task<QuitCloseResult> CloseAsync(GameCandidate game, TimeSpan timeout, CancellationToken cancellationToken, TimeSpan? leavingTimeout = null)
    {
        ArgumentNullException.ThrowIfNull(game);

        ProcessIdentity process = game.Process;
        bool elevated = game.Elevated;
        if (!elevated && game.Window != 0)
        {
            WindowCloseResult request = _windows.RequestCloseWindow(process, game.Window);
            if (request == WindowCloseResult.Gone)
            {
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.QuitClosed, "quit: '" + process.Name + "' was already gone");
                return QuitCloseResult.Closed;
            }

            elevated = request == WindowCloseResult.Denied;
        }

        if (elevated && !await ThroughTaskAsync(ElevatedCloseOperation.Close, process, cancellationToken).ConfigureAwait(false))
        {
            StillOpen(process);
            return QuitCloseResult.AdministratorRefused;
        }

        DateTimeOffset askedAt = _time.GetUtcNow();
        _live.CloseRequested(process, askedAt);
        LeavingGameWait? leaving = _leaving is { On: true } ? _leaving : null;

        // "End session" has the person in front of the curtain; "Quit" in Moonlight has nobody (CE1).
        TimeSpan? askAfter = leavingTimeout is null ? null : LeavingGameRule.AskAfter;
        TimeSpan shownLimit = leaving is null || leavingTimeout is not null ? timeout : LeavingGameRule.RequestHolds;
        string timeoutText = ((int)shownLimit.TotalMilliseconds).ToString(CultureInfo.InvariantCulture);
        _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.QuitAsked, "quit: asked '" + process.Name + "' to close; waiting up to " + timeoutText + " ms");
        if (leaving is not null)
        {
            LeavingGameResult left = await leaving.RunAsync(process, elevated, askedAt, shownLimit, askAfter, cancellationToken).ConfigureAwait(false);
            return left switch
            {
                LeavingGameResult.Left or LeavingGameResult.Ended => Closed(process),
                LeavingGameResult.EndChosen when await EndChosenAsync(process, elevated, cancellationToken).ConfigureAwait(false) => Closed(process),
                LeavingGameResult.Kept => QuitCloseResult.Kept,
                _ => StillOpen(process),
            };
        }

        Task<bool> ExitedAsync(TimeSpan wait) => elevated
            ? _elevated.WaitForExitAsync(process, wait, cancellationToken)
            : _processes.WaitForExitAsync(process, wait, cancellationToken);

        bool exited = await ExitedAsync(timeout).ConfigureAwait(false);
        if (!exited && leavingTimeout is { } whole && whole > timeout && !_windows.HasShownWindow(process))
        {
            string more = (whole - timeout).TotalMilliseconds.ToString(CultureInfo.InvariantCulture);
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.QuitAsked, "quit: '" + process.Name + "' has no window any more and is still leaving; waiting up to " + more + " ms more");
            exited = await ExitedAsync(whole - timeout).ConfigureAwait(false);
        }

        if (!exited)
        {
            return StillOpen(process);
        }

        return Closed(process);
    }

    /// <summary>The person chose on the curtain to end the game that keeps its window: the game goes with what it started or, when
    /// it runs as administrator, through the scheduled task. False when it is still there.</summary>
    private async Task<bool> EndChosenAsync(ProcessIdentity process, bool elevated, CancellationToken cancellationToken)
    {
        _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.QuitAsked, "quit: the person chose to end '" + process.Name + "'");
        if (!elevated)
        {
            return await GameEnding.EndAsync(_windows, _processes, process, _settings.Current, _log, alone: false, cancellationToken).ConfigureAwait(false);
        }

        return await ThroughTaskAsync(ElevatedCloseOperation.Kill, process, cancellationToken).ConfigureAwait(false)
            && await _elevated.WaitForExitAsync(process, _elevatedEndCheck, cancellationToken).ConfigureAwait(false);
    }

    private QuitCloseResult Closed(ProcessIdentity process)
    {
        _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.QuitClosed, "quit: '" + process.Name + "' closed");
        return QuitCloseResult.Closed;
    }

    /// <summary>A game that runs as administrator is asked, or ended, through the scheduled task (ADR 0017);
    /// false when the task did not do it (the reason goes to the log). Never opens a UAC prompt.</summary>
    private async Task<bool> ThroughTaskAsync(ElevatedCloseOperation operation, ProcessIdentity process, CancellationToken cancellationToken)
    {
        ElevatedCloseAttempt attempt = await _elevated.RunAsync(operation, process, cancellationToken).ConfigureAwait(false);
        if (attempt.Status == ElevatedCloseStatus.Unknown
            || (attempt.Status == ElevatedCloseStatus.Finished
                && attempt.ExitCode is (int)ElevatedCloseReason.Done or (int)ElevatedCloseReason.NotFound))
        {
            // NotFound: the wait below tells whether it is really gone.
            return true;
        }

        string why = attempt.Status == ElevatedCloseStatus.Finished
            ? ElevatedCloseReasons.Describe(attempt.ExitCode ?? (int)ElevatedCloseReason.UnexpectedError, attempt.Detail)
            : "closing administrator games is not allowed or the scheduled task could not start" + attempt.LogSuffix;
        _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.QuitAdminRefused, "quit: '" + process.Name + "' runs as administrator and was not " + (operation == ElevatedCloseOperation.Close ? "asked to close" : "ended") + ": " + why);
        return false;
    }

    private QuitCloseResult StillOpen(ProcessIdentity process)
    {
        _log.Write(
            DiagnosticLevel.Warning,
            Area,
            DiagnosticEvents.QuitStillOpen,
            "quit: game still open after quit: '" + process.Name + "' was only asked to close, never ended");
        return QuitCloseResult.StillOpen;
    }
}

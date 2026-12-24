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

    /// <summary>It is stuck, but could not be ended or is not ours to end; the reason is in the log.</summary>
    NotEnded,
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

    public bool On => settings.Current.Features.IsEnabled(FeatureCatalog.EndStuckGameKey);

    /// <param name="process">The game, already asked to close (or without a window to ask).</param>
    /// <param name="elevated">It runs as administrator.</param>
    /// <param name="askedAt">When it was asked.</param>
    /// <param name="shownLimit">How long after that a game with a window is given up on.</param>
    /// <param name="cancellationToken">Stops the wait and leaves the game as it is.</param>
    public async Task<LeavingGameResult> RunAsync(
        ProcessIdentity process, bool elevated, DateTimeOffset askedAt, TimeSpan shownLimit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(process);

        // Taken now: another game may start before this one leaves.
        string? folder = live.Current.Game.Folder;
        LeavingGame game = LeavingGameRule.Start(askedAt, _last is { } last && last.Process == process ? last.Game : null);
        LeavingGameResult? result = null;
        while (result is null)
        {
            bool isFrozen = frozen() == process;
            LeavingGameStep step;
            (game, step) = LeavingGameRule.Read(game, time.GetUtcNow(), windows.HasShownWindow(process), isFrozen, shownLimit);
            if (step == LeavingGameStep.End && AnotherPartShows(process, folder, askedAt))
            {
                (game, step) = LeavingGameRule.Read(game, time.GetUtcNow(), hasWindow: true, isFrozen, shownLimit);
            }

            _last = new LastReading(process, game);
            if (!isFrozen)
            {
                live.GameLeaving(process, game.GoneAt);
            }

            if (await ExitedAsync(process, elevated, step == LeavingGameStep.Wait ? Reading : TimeSpan.Zero, cancellationToken).ConfigureAwait(false))
            {
                result = LeavingGameResult.Left;
            }
            else if (step == LeavingGameStep.StillOpen || !On)
            {
                result = LeavingGameResult.StillOpen;
            }
            else if (step == LeavingGameStep.End)
            {
                result = await EndAsync(process, elevated, cancellationToken).ConfigureAwait(false);
            }
        }

        live.GameLeaving(process, goneAt: null);
        return result.Value;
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

    private async Task<LeavingGameResult> EndAsync(ProcessIdentity process, bool elevated, CancellationToken cancellationToken)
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
                log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CloseStuckEnded, "ended '" + process.Name + "': it was asked to close and stayed " + seconds + " s without a window (" + layout + ")");
                return LeavingGameResult.Ended;
            }

            why = "Windows did not end it";
        }

        log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.CloseStuckLeft, "'" + process.Name + "' is stuck without a window and was not ended: " + why);
        return LeavingGameResult.NotEnded;
    }

    private sealed record LastReading(ProcessIdentity Process, LeavingGame Game);
}

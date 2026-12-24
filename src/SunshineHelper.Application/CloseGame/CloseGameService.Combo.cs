using System.Globalization;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.CloseGame;

/// <summary>The round of the close-game combo: a second hold ends the game that waits; a first one looks for the game in front.</summary>
public sealed partial class CloseGameService
{
    /// <summary>Runs one round for a hold of the close-game combo.</summary>
    public async Task<CloseGameOutcome> HandleComboAsync(CancellationToken cancellationToken)
    {
        if (Interlocked.CompareExchange(ref _busy, 1, 0) != 0)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CloseIgnored, "combo ignored: still waiting for the previous game to close");
            return new CloseGameOutcome(CloseGameResult.Busy);
        }

        try
        {
            return await RunAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            Volatile.Write(ref _busy, 0);
        }
    }

    private async Task<CloseGameOutcome> RunAsync(CancellationToken cancellationToken)
    {
        AppSettings settings = _settings.Current;
        CloseGameSettings closeGame = settings.Controller.CloseGame;
        if (!closeGame.Enabled)
        {
            return new CloseGameOutcome(CloseGameResult.Disabled);
        }

        CloseConfirmation.Taken taken = _confirmation.Take(heedCooldown: true);
        if (taken.CoolingDown)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CloseIgnored, "combo ignored: pause after the last round");
            return new CloseGameOutcome(CloseGameResult.CoolingDown);
        }

        LogExpired(taken);
        if (taken.Confirmed is { } pending)
        {
            return await AnnounceAsync(pending, () => ForceAsync(pending, settings, cancellationToken)).ConfigureAwait(false);
        }

        SessionStatus status = await _session.ReadAsync(cancellationToken).ConfigureAwait(false);
        if (status.Kind != SessionStatusKind.Active || status.Since is not { } sessionStartedAt)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CloseIgnored, "combo ignored: no stream is on");
            return new CloseGameOutcome(CloseGameResult.NoSession);
        }

        ForegroundWindow foreground = _windows.GetForeground();
        if (foreground.Status == ForegroundStatus.NotInspectable)
        {
            _log.Write(
                DiagnosticLevel.Warning,
                Area,
                DiagnosticEvents.CloseNotInspectable,
                "the program in the foreground could not be identified; nothing was closed");
            return new CloseGameOutcome(CloseGameResult.NotInspectable);
        }

        if (foreground.Status is not (ForegroundStatus.Found or ForegroundStatus.Elevated) || foreground.Process is not { } process)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CloseIgnored, "combo ignored: no window in the foreground");
            return new CloseGameOutcome(CloseGameResult.NoTarget);
        }

        var target = new Target(process, foreground.Status == ForegroundStatus.Elevated);
        nint window = foreground.Window;
        CloseGameProtectionReason reason = CloseGameProtection.Check(process, sessionStartedAt, settings);
        if (reason == CloseGameProtectionReason.Launcher)
        {
            // Some launchers (Playnite in fullscreen) keep the foreground while the game
            // they started is on screen. The launcher itself stays untouchable; the target
            // becomes the one game it started during the stream, or nothing.
            (Target? game, nint gameWindow, CloseGameOutcome? refused) = FindLauncherGame(process, sessionStartedAt, settings);
            if (game is null)
            {
                return refused!;
            }

            target = game;
            window = gameWindow;
        }
        else if (reason != CloseGameProtectionReason.None)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CloseProtected, "'" + process.Name + "' is protected (" + Describe(reason) + "); nothing was closed");
            return new CloseGameOutcome(CloseGameResult.Protected, process.Name, reason);
        }

        return await AnnounceAsync(target, () => CloseTargetAsync(target, window, settings, cancellationToken)).ConfigureAwait(false);
    }

    /// <summary>The game the launcher in the foreground started: a descendant of it with a
    /// visible window, started during the stream and not protected. Exactly one, or nothing:
    /// with none or several the app does not guess.</summary>
    private (Target? Game, nint Window, CloseGameOutcome? Refused) FindLauncherGame(
        ProcessIdentity launcher, DateTimeOffset sessionStartedAt, AppSettings settings)
    {
        LauncherGames found = GameTargetFinder.FindLauncherGames(_windows, launcher, sessionStartedAt, settings);
        var games = new List<(Target Game, nint Window)>();
        foreach (var candidate in found.Games)
        {
            games.Add((new Target(candidate.Process, candidate.Elevated), candidate.Window));
        }

        if (games.Count == 1)
        {
            _log.Write(
                DiagnosticLevel.Info,
                Area,
                DiagnosticEvents.CloseLauncherTarget,
                "'" + launcher.Name + "' (the launcher) is in front; closing the game it started, '" + games[0].Game.Process.Name + "'");
            return (games[0].Game, games[0].Window, null);
        }

        if (games.Count > 1)
        {
            string count = games.Count.ToString(CultureInfo.InvariantCulture);
            string names = string.Join(", ", games.Select(game => game.Game.Process.Name));
            _log.Write(
                DiagnosticLevel.Info,
                Area,
                DiagnosticEvents.CloseLauncherTarget,
                "'" + launcher.Name + "' (the launcher) is in front and started " + count + " programs with a window during the stream (" + names + "); the app does not guess, nothing was closed");
            return (null, 0, new CloseGameOutcome(CloseGameResult.AmbiguousTarget, launcher.Name, CloseGameProtectionReason.Launcher));
        }

        if (found.NotInspectable > 0)
        {
            _log.Write(
                DiagnosticLevel.Warning,
                Area,
                DiagnosticEvents.CloseLauncherTarget,
                "'" + launcher.Name + "' (the launcher) is in front and the game it started could not be identified; nothing was closed");
            return (null, 0, new CloseGameOutcome(CloseGameResult.NotInspectable, launcher.Name, CloseGameProtectionReason.Launcher));
        }

        _log.Write(
            DiagnosticLevel.Info,
            Area,
            DiagnosticEvents.CloseLauncherTarget,
            "'" + launcher.Name + "' is protected (it is the launcher) and started no game with a window during the stream; nothing was closed");
        return (null, 0, new CloseGameOutcome(CloseGameResult.Protected, launcher.Name, CloseGameProtectionReason.Launcher));
    }
}

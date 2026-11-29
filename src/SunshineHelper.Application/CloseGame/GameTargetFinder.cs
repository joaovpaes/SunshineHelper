using SunshineHelper.Application.Launcher;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.Application.CloseGame;

/// <summary>A program with a window that may be acted on as "the game".</summary>
/// <param name="Process">The process, by PID and start time.</param>
/// <param name="Window">Its visible main window.</param>
/// <param name="Elevated">True when it runs as administrator (the app reaches it only
/// through the scheduled task, docs/adr/0017-fechar-jogo-de-administrador.md).</param>
public sealed record GameCandidate(ProcessIdentity Process, nint Window, bool Elevated);

/// <summary>The games a launcher started during the stream.</summary>
/// <param name="Games">The programs with a window that pass every protection.</param>
/// <param name="NotInspectable">Programs with a window that could not be identified at all.</param>
public sealed record LauncherGames(IReadOnlyList<GameCandidate> Games, int NotInspectable);

/// <summary>
/// Finds "the game" when the launcher is the one in front: some launchers (Playnite in
/// fullscreen) keep the foreground while the game they started is on screen
/// (docs/adr/0016-fechar-jogo-pelo-controle.md, "Quem é o alvo"). Shared by closing the game
/// and by pausing it while the overlay is open (docs/adr/0019-pausar-o-jogo-e-combos-menos-intrusivos.md),
/// so both follow exactly the same protections. The caller decides what one, none or several
/// candidates mean.
/// </summary>
public static class GameTargetFinder
{
    /// <summary>The programs with a window that <paramref name="launcher"/> started and that pass
    /// <see cref="CloseGameProtection.Check"/>, the ones running as administrator included.</summary>
    public static LauncherGames FindLauncherGames(
        IGameWindowController windows,
        ProcessIdentity launcher,
        DateTimeOffset sessionStartedAt,
        AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(launcher);
        ArgumentNullException.ThrowIfNull(settings);

        LaunchedWindows launched = windows.GetWindowedDescendants(launcher);
        var games = new List<GameCandidate>();
        foreach (var candidate in launched.Windows)
        {
            if (CloseGameProtection.Check(candidate.Process, sessionStartedAt, settings) == CloseGameProtectionReason.None)
            {
                games.Add(new GameCandidate(candidate.Process, candidate.Window, Elevated: false));
            }
        }

        foreach (var candidate in launched.Elevated)
        {
            if (CloseGameProtection.Check(candidate.Process, sessionStartedAt, settings) == CloseGameProtectionReason.None)
            {
                games.Add(new GameCandidate(candidate.Process, candidate.Window, Elevated: true));
            }
        }

        return new LauncherGames(games, launched.NotInspectable);
    }
}

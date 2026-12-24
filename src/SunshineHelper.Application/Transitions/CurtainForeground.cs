using SunshineHelper.Application.Channel;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Launcher;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Application.Transitions;

/// <summary>
/// Who is in front, as the curtain sees it (ROADMAP REF10): the last window read, whether it is what the curtain waits for, a
/// store, a question or Playnite, and since when a game that does not fill the screen is there. Only reads.
/// </summary>
internal sealed class CurtainForeground
{
    private const string DefaultPlaynite = "Playnite.FullscreenApp";

    private readonly IGameWindowController _windows;
    private readonly IWindowCoverage _coverage;
    private readonly IGameProcessSearch _search;
    private readonly PauseTargetResolver _targets;
    private readonly LauncherIdentifier _launchers;
    private readonly ICurrentSettingsProvider _settings;
    private readonly TimeProvider _time;
    private readonly LiveSessionOwner _live;
    private readonly CurtainWatches _watches;
    private readonly CurtainTimings _timings;
    private (int Process, DateTimeOffset Since)? _windowed;

    /// <param name="windows">The window in front.</param>
    /// <param name="coverage">Whether a window fills the screen or asks something.</param>
    /// <param name="search">The programs that run from the game's folder.</param>
    /// <param name="targets">The game Playnite says is running.</param>
    /// <param name="launchers">Which store a program belongs to.</param>
    /// <param name="settings">The names of Playnite's programs.</param>
    /// <param name="time">The time.</param>
    /// <param name="live">What is known of the stream and of the game.</param>
    /// <param name="watches">Tells the goodbye dialogs of a Playnite that left.</param>
    /// <param name="timings">The limits of the curtain.</param>
    public CurtainForeground(
        IGameWindowController windows,
        IWindowCoverage coverage,
        IGameProcessSearch search,
        PauseTargetResolver targets,
        LauncherIdentifier launchers,
        ICurrentSettingsProvider settings,
        TimeProvider time,
        LiveSessionOwner live,
        CurtainWatches watches,
        CurtainTimings timings)
    {
        _windows = windows;
        _coverage = coverage;
        _search = search;
        _targets = targets;
        _launchers = launchers;
        _settings = settings;
        _time = time;
        _live = live;
        _watches = watches;
        _timings = timings;
    }

    /// <summary>The window in front the last time the curtain acted on one; null before the first.</summary>
    public ForegroundWindow? Last { get; private set; }

    /// <summary>The game in front in the reading kept by <see cref="Keep"/>; null when it is not, or only just came.</summary>
    public (ProcessIdentity Process, nint Window)? Game { get; private set; }

    /// <summary>The program name only (never the title, which can carry the user's name).</summary>
    public string Name => Last?.Process?.Name ?? "none";

    public ForegroundWindow Read() => _windows.GetForeground();

    /// <summary>From now on this is the window the curtain talks about.</summary>
    public void Keep(ForegroundWindow seen)
    {
        Last = seen;
        Game = null;
    }

    /// <summary>A game is starting: a window seen before does not count for it.</summary>
    public void ForgetWindowedGame() => _windowed = null;

    /// <summary>The store the window belongs to; null when it is of none.</summary>
    public CurtainLauncher? StoreOf(ForegroundWindow seen) => seen.Process is { } process ? _launchers.Of(process) : null;

    /// <summary>What the window is for the curtain of <paramref name="state"/>; <paramref name="store"/> is
    /// <see cref="StoreOf"/> of the same window.</summary>
    public CurtainFront Classify(CurtainState state, ForegroundWindow seen, CurtainLauncher? store) =>
        IsTarget(state, seen) ? CurtainFront.Target
            : store is { } launcher ? (LauncherCatalog.Of(launcher).WaitsForPlay ? CurtainFront.WaitingLauncher : CurtainFront.KnownLauncher)
            : seen.Window != 0 && _coverage.IsQuestion(seen.Window) ? CurtainFront.Question
            : IsPlaynite(seen) || seen.Process?.Id == Environment.ProcessId ? CurtainFront.NotInTheWay
            : CurtainFront.Other;

    public IReadOnlyList<string> PlayniteNames()
    {
        IReadOnlyList<string> named = _settings.Current.Launcher.ProcessNames;
        return named.Count == 0 ? [DefaultPlaynite] : named;
    }

    public bool IsPlaynite(ForegroundWindow front) =>
        front.Process is { } process && PlayniteNames().Contains(process.Name, StringComparer.OrdinalIgnoreCase);

    private bool IsTarget(CurtainState state, ForegroundWindow front)
    {
        CurtainTarget target = CurtainRule.TargetOf(state.Kind);
        if (target == CurtainTarget.None || front.Process is not { } process)
        {
            return false;
        }

        if (target == CurtainTarget.Playnite)
        {
            if (state.Kind == CurtainKind.PlayniteLeft && _watches.IsLeftoverOfPlaynite(process, front.Window))
            {
                return false;
            }

            // Resuming a paused stream: the game is still in front and Playnite will not come (D-CORTINA-RETOMADA).
            if (state.Kind == CurtainKind.Connect && _live.Current.ProfileApplied() && !IsPlaynite(front))
            {
                return GameInFront(process, front.Window);
            }

            // Closing: Playnite is in front but may still say the game is running (seen on the tablet, E23c).
            DateTimeOffset now = _time.GetUtcNow();
            LiveGameFacts game = _live.Current.Game;
            if (state.Kind is CurtainKind.Close or CurtainKind.GameEnded
                && ((game.FollowedByPlaynite == true && CurtainRule.AwaitsStopped(state, now, _timings)) || now - game.StoppedAt < CurtainService.RunningScreenFade))
            {
                return false;
            }

            // Playnite's loading picture is a small window of the same program: the desktop still shows around it
            // (seen on the tablet, E23c). Full-screen Playnite is ready only when its window fills the screen.
            return IsPlaynite(front)
                && (!process.Name.EndsWith("FullscreenApp", StringComparison.OrdinalIgnoreCase) || _coverage.CoversItsMonitor(front.Window));
        }

        return GameInFront(process, front.Window);
    }

    private bool GameInFront(ProcessIdentity process, nint window)
    {
        if (PlayniteNames().Contains(process.Name, StringComparer.OrdinalIgnoreCase)
            || _launchers.Of(process) is not null || !IsTheGame(process.Id))
        {
            _windowed = null;
            return false;
        }

        if (_coverage.CoversItsMonitor(window))
        {
            Game = (process, window);
            return true;
        }

        if (_windowed?.Process != process.Id)
        {
            _windowed = (process.Id, _time.GetUtcNow());
        }

        bool stayed = _time.GetUtcNow() - _windowed.Value.Since >= CurtainService.WindowedGameGrace;
        Game = stayed ? (process, window) : null;
        return stayed;
    }

    /// <summary>The notice's folder first; then what the extension's record says about the running game.</summary>
    private bool IsTheGame(int process) =>
        (_live.Current.Game.Folder is { } folder && _search.WindowedInFolder(folder).Any(found => found.Process.Id == process))
        || _targets.Resolve(_settings.Current)?.Game?.Process.Id == process;
}

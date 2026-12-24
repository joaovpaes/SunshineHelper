using System.Globalization;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Launcher;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Application.Transitions;

/// <summary>The curtain on screen, as <see cref="CurtainService"/> uses it.</summary>
public interface ICurtainSurface
{
    /// <summary>Draws <paramref name="view"/> and, when it is not up yet, fades it in.</summary>
    void Show(CurtainView view);

    /// <summary>Draws <paramref name="view"/> on the curtain that is up.</summary>
    void Update(CurtainView view);

    void Hide();

    /// <summary>The small label that says the curtain is pulled back (screen 39 of the prototype).</summary>
    void ShowRetracted();

    void HideRetracted();

    /// <summary>Tells the person the curtain gave up waiting.</summary>
    void NoticeTimeout();
}

/// <summary>What the curtain reads of a window. Read-only.</summary>
public interface IWindowCoverage
{
    /// <summary>Whether the window fills the screen it is on.</summary>
    bool CoversItsMonitor(nint window);

    /// <summary>Whether the window is a standard question box of Windows (Playnite's safe-mode question is one).</summary>
    bool IsQuestion(nint window);
}

/// <summary>What the curtain does to other programs' windows. It never closes one.</summary>
public interface ICurtainWindows
{
    /// <summary>Asks without waiting for the program; false when Windows refuses (a program run as administrator).</summary>
    bool Minimize(nint window);

    /// <summary>Brings back a minimized window and puts it in front, away from the caller's thread like
    /// <see cref="FocusAsync"/>; false when Windows refuses or it is gone.</summary>
    Task<bool> RestoreAsync(nint window);

    /// <summary>Puts the main window of <paramref name="process"/> in front, with the overlay's ways of getting past
    /// Windows refusing a background app (ADR 0034: the simple request is not enough). Away from the caller's thread: a
    /// refused request takes ~0.3 s, and the curtain would stop moving at each one.</summary>
    Task<bool> FocusAsync(ProcessIdentity process);
}

/// <summary>
/// Connects <see cref="CurtainRule"/> to what happens (E23c, docs/adr/0034-transicoes-sem-windows.md): the start and the
/// end of the stream, Playnite's notices, closing a game, and what is in front. It reads windows, brings Playnite to the
/// front and minimizes a known store window in the way; nothing is closed or paused from here. What it hears of the stream and
/// of the game, the stores it sees and whether it is up are noted in <see cref="LiveSessionOwner"/> and read from there
/// (ADR 0069). Not thread-safe: the app calls it on the UI thread.
/// </summary>
public sealed class CurtainService
{
    /// <summary>A notice older than this is from another moment (the app just started, or the file was touched).</summary>
    public static readonly TimeSpan NoticeMaxAge = TimeSpan.FromSeconds(10);

    /// <summary>How often the app reads the window in front while the curtain is up.</summary>
    public static readonly TimeSpan ReadInterval = TimeSpan.FromMilliseconds(250);

    /// <summary>How long a game window that does not fill the screen must stay in front to count: several games open in
    /// a window for a moment before going full screen, with the desktop around it (seen on the tablet, E23c).</summary>
    public static readonly TimeSpan WindowedGameGrace = TimeSpan.FromSeconds(5);

    /// <summary>After Playnite says a game stopped, its "game running" screen is still fading out for a moment.</summary>
    public static readonly TimeSpan RunningScreenFade = TimeSpan.FromSeconds(1.5);

    private const string Area = "curtain";
    private const string DefaultPlaynite = "Playnite.FullscreenApp";

    private readonly ICurtainSurface _surface;
    private readonly IWindowCoverage _coverage;
    private readonly ICurtainWindows _curtainWindows;
    private readonly IGameWindowController _windows;
    private readonly IProcessController _processes;
    private readonly IGameProcessSearch _search;
    private readonly PauseTargetResolver _targets;
    private readonly ICurrentSettingsProvider _settings;
    private readonly IPlayniteNoticeSource _notices;
    private readonly ICurtainCovers _covers;
    private readonly TimeProvider _time;
    private readonly IDiagnosticLog _log;
    private readonly IGameWindowWatch _gameWatch;
    private readonly IPlayniteGameReader _playniteGame;
    private readonly LiveSessionOwner _live;
    private readonly CurtainTimings _timings = CurtainTimings.Default;

    private CurtainState _state = CurtainState.Hidden;
    private PlayniteNotice? _lastNotice;
    private CurtainCover _cover = CurtainCover.Generated;
    private string? _coverGame;
    private DesiredEnvironment _desired = new();
    private CurtainCard? _card;
    private (int Process, DateTimeOffset Since)? _windowed;
    private ForegroundWindow? _front;

    /// <summary>The store of the question on screen: another one can come to the front before the person answers.</summary>
    private LiveStoreFacts? _asking;
    private bool _questionInFront;
    private GamepadButtons? _heldBefore;
    private LauncherGameReport? _report;
    private (ProcessIdentity Process, nint Window)? _gameFront;

    /// <summary>The last request for the front. One that Windows refuses takes longer than the time between two readings, so
    /// the next waits for it: never two at once.</summary>
    private Task _focusing = Task.CompletedTask;

    private IDisposable? _watching;

    /// <summary>Playnite's window, watched for the person leaving by its own menu (I43c); kept after it went, to tell the
    /// goodbye dialogs of the same program from a Playnite that came back.</summary>
    private (ProcessIdentity Process, nint Window)? _playnite;
    private IDisposable? _watchingPlaynite;
    private readonly LauncherIdentifier _launchers;
    private readonly Func<bool>? _gateRunning;
    private readonly SessionCursor? _cursor;

    public CurtainService(
        ICurtainSurface surface,
        IWindowCoverage coverage,
        ICurtainWindows actions,
        IGameWindowController windows,
        IProcessController processes,
        IGameProcessSearch search,
        PauseTargetResolver targets,
        ICurrentSettingsProvider settings,
        IPlayniteNoticeSource notices,
        ICurtainCovers covers,
        TimeProvider time,
        IDiagnosticLog log,
        IGameWindowWatch gameWatch,
        IPlayniteGameReader playniteGame,
        LauncherIdentifier launchers,
        LiveSessionOwner live,
        Func<bool>? gateRunning = null,
        SessionCursor? cursor = null)
    {
        _surface = surface;
        _coverage = coverage;
        _curtainWindows = actions;
        _windows = windows;
        _processes = processes;
        _search = search;
        _targets = targets;
        _settings = settings;
        _notices = notices;
        _covers = covers;
        _time = time;
        _log = log;
        _gameWatch = gameWatch;
        _playniteGame = playniteGame;
        _launchers = launchers;
        _live = live;
        _gateRunning = gateRunning;
        _cursor = cursor;
    }

    /// <summary>True while the app must call <see cref="Tick"/>.</summary>
    public bool IsActive => _state.Phase != CurtainPhase.Hidden;

    /// <summary>True while the curtain leads out of the stream: the app then keeps it above everything and hides the mouse
    /// pointer over it.</summary>
    public bool EndsSession => IsActive && CurtainRule.EndsSession(_state.Kind);

    /// <summary>True while the app must read the controller and call <see cref="Buttons"/>.</summary>
    public bool NeedsController => _state.Phase == CurtainPhase.Attention;

    /// <summary>What is held on the controllers while the curtain asks about a store. A button already held when the
    /// question appeared does not answer it.</summary>
    public void Buttons(GamepadButtons held)
    {
        if (!NeedsController)
        {
            return;
        }

        GamepadButtons pressed = _heldBefore is { } before ? held & ~before : GamepadButtons.None;
        _heldBefore = held;
        if (pressed.HasFlag(GamepadButtons.A))
        {
            Do(CurtainRule.PressA(_state, _time.GetUtcNow()), "the person asked to see the launcher");
        }
        else if (pressed.HasFlag(GamepadButtons.B))
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CurtainLauncher, "keeps waiting (B)");
            Do(CurtainRule.PressB(_state), "the person keeps waiting");
        }
    }

    /// <summary>The choice of the profile the stream connected with. The curtain of an ending session outlives its
    /// stream.</summary>
    private bool On => _live.Current.Stream is not { Curtain: false };

    private bool Streaming => _live.Current.Stream is not null;

    private bool ProfileApplied => _live.Current.Stream is { Applied: true };

    /// <summary>What is known about the game.</summary>
    private LiveGameFacts Game => _live.Current.Game;

    /// <summary>The window of the game while it is watched; null when none is, or when it already went.</summary>
    private LiveGameWindow? WatchedGame => Game.Window is { GoneAt: null } window ? window : null;

    public void StreamStarting(string device, ClientProfile profile, DesiredEnvironment desired)
    {
        StopWatchingGame();
        StopWatchingPlaynite();
        _live.StreamStarting(device, profile.Name, profile.Curtain.Show);
        _desired = desired;
        _card = CardOf(profile.Curtain);
        if (!On)
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CurtainShown, "not shown: off for this profile");
            Do(CurtainRule.End(_state), "this profile has no curtain");
            return;
        }

        Open(CurtainKind.Connect);

        // Playnite said "starting" in the stream before the pause, and the end of that stream forgot it: closing the game
        // must still wait for its "game running" screen to go (D-CORTINA-FECHAR-APOS-RETOMADA).
        bool gameOpen = _playniteGame.GameIsOpen();
        _live.PlayniteAnswered(gameOpen);
        if (gameOpen)
        {
            LogNotice("the stream starts with a game open in Playnite");
        }
    }

    private CurtainCard CardOf(ProfileCurtainSettings curtain) => new(
        curtain.IconId,
        curtain.ColorId,
        On && curtain is { Kind: CurtainCardKind.Image, ImageFile: { } file } ? _covers.CardImage(file) : null);

    public void StreamApplied(bool ok)
    {
        if (!ok)
        {
            StreamEnded();
            return;
        }

        _live.ProfileApplied();
        if (IsActive && _state.Kind == CurtainKind.Connect)
        {
            _surface.Update(View());
        }
    }

    public void StreamEnded()
    {
        StopWatchingGame();
        StopWatchingPlaynite();
        _live.StreamEnded();
        LogLauncherReport();
        Do(CurtainRule.StreamEnded(_state, _time.GetUtcNow(), _timings), "the stream ended");
    }

    /// <summary>Ending the session reached <paramref name="stage"/>: the first one brings the curtain, the others only
    /// change its lines. One that left meanwhile (a question in front) does not come back.</summary>
    public void EndSessionStage(EndSessionStage stage)
    {
        if (!Streaming)
        {
            return;
        }

        bool first = _live.Current.Ending is null;
        _live.EndingReached(stage);
        if (first)
        {
            StopWatchingGame();
            Open(CurtainKind.EndSession);
        }
        else if (IsActive && _state.Kind == CurtainKind.EndSession)
        {
            _surface.Update(View());
        }
    }

    /// <summary>Ending the session finished. When it stopped halfway the stream goes on: the person must see why.</summary>
    public void EndSessionFinished(EndSessionResult result)
    {
        _live.EndingFinished();
        if (result != EndSessionResult.Ended && _state.Kind == CurtainKind.EndSession)
        {
            Do(CurtainRule.End(_state), "ending the session stopped");
        }
    }

    /// <summary>The extension wrote its notice file.</summary>
    public void NoticeChanged()
    {
        // Every way out writes a line: a start that never brought the curtain left no trace (E23-AVISO-INICIO).
        string? text = _notices.Read();
        if (PlayniteNotice.TryParse(text) is not { } notice)
        {
            LogNotice("notice ignored: " + (text is null ? "the file could not be read" : "not understood"));
            return;
        }

        if (notice == _lastNotice)
        {
            return;
        }

        TimeSpan age = _time.GetUtcNow() - notice.At;
        if (age > NoticeMaxAge)
        {
            LogNotice(string.Create(CultureInfo.InvariantCulture, $"notice ignored: {notice.Kind} is {age.TotalSeconds:0} s old"));
            return;
        }

        LogNotice("notice: " + notice.Kind + (!Streaming ? " (no stream)" : On ? string.Empty : " (curtain off)"));
        _lastNotice = notice;
        Note(notice);

        // Playnite can say "stopped" while a game of the Xbox store still runs (D-CORTINA-FECHAR-SOZINHA): with that
        // game in front there is nothing to cover, and its window keeps being watched for the real end.
        if (Streaming && notice.Kind == PlayniteNoticeKind.Stopped && WatchedGame is { } watched
            && _windows.GetForeground().Process?.Id == watched.Process.Id)
        {
            LogNotice("stopped ignored: the game is still in front");
            return;
        }

        StopWatchingGame();
        if (!Streaming)
        {
            return;
        }

        switch (notice.Kind)
        {
            case PlayniteNoticeKind.Starting:
                LogLauncherReport();
                _report = new LauncherGameReport(notice.Source, watched: On);
                _windowed = null;
                ChooseCover(processId: 0);
                Open(CurtainKind.Launch);
                break;
            case PlayniteNoticeKind.Cancelled:
                LogLauncherReport();
                Do(CurtainRule.Cancelled(_state, _time.GetUtcNow(), _timings), "the start was cancelled");
                break;
            default:
                // No start seen (the stream began with the game running): nothing was watched.
                _report ??= new LauncherGameReport(notice.Source, watched: false);
                LogLauncherReport();

                // With Playnite already in front there is nothing to cover.
                ForegroundWindow inFront = _windows.GetForeground();
                if (IsActive || !PlayniteInFront(inFront))
                {
                    _live.GameNamed(notice.Name);
                    ChooseCover(processId: 0);
                    Open(CurtainKind.GameEnded);
                }
                else
                {
                    WatchPlaynite(inFront);
                }

                break;
        }
    }

    /// <summary>What Playnite told, for whoever else needs it: noted with or without a stream (ADR 0069).</summary>
    private void Note(PlayniteNotice notice)
    {
        switch (notice.Kind)
        {
            case PlayniteNoticeKind.Starting:
                _live.GameStarting(notice.Name, notice.Source, notice.InstallDirectory, notice.CoverPath);
                break;
            case PlayniteNoticeKind.Cancelled:
                _live.StartCancelled();
                break;
            default:
                _live.GameStopped(_time.GetUtcNow());
                break;
        }
    }

    private void LogNotice(string message) =>
        _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CurtainNotice, message);

    /// <summary>A game is about to be asked to close (overlay or View + Y).</summary>
    public void CloseStarted(string? game, string? processName = null)
    {
        if (!Streaming)
        {
            return;
        }

        _live.GameClosing(game);
        StopWatchingGame();
        IReadOnlyList<ProcessIdentity> running = processName is null ? [] : _processes.FindByNames([processName]);
        ChooseCover(running.Count > 0 ? running[0].Id : 0);
        Open(CurtainKind.Close);
    }

    /// <summary>The close round is over. A game that was asked and has not left yet (<paramref name="stillClosing"/>)
    /// can take ~30 s more, so it stays covered up to <see cref="CurtainTimings.CloseLinger"/> and a window that asks
    /// something still takes the curtain away (D-CORTINA-FECHAR-DEMORADO). Any other game that stayed open is uncovered
    /// at once.</summary>
    public void CloseSettled(bool gone, bool stillClosing = false)
    {
        if (!IsActive || _state.Kind != CurtainKind.Close)
        {
            return;
        }

        if (gone)
        {
            Do(CurtainRule.GameLeft(_state, _time.GetUtcNow(), _timings), "the game left");
        }
        else if (stillClosing)
        {
            _state = CurtainRule.Linger(_state, _timings);
        }
        else
        {
            Do(CurtainRule.End(_state), "the game did not close");
        }
    }

    public void Tick()
    {
        if (!IsActive)
        {
            return;
        }

        if (!On)
        {
            Do(CurtainRule.End(_state), "the switch was turned off");
            return;
        }

        ForegroundWindow seen = _windows.GetForeground();
        if (CameBack(seen))
        {
            return;
        }

        _front = seen;
        _gameFront = null;
        CurtainLauncher? store = seen.Process is { } process ? _launchers.Of(process) : null;
        _report?.Read(store);

        CurtainFront front = TargetInFront(CurtainRule.TargetOf(_state.Kind), seen) ? CurtainFront.Target
            : store is { } launcher ? (LauncherCatalog.Of(launcher).WaitsForPlay ? CurtainFront.WaitingLauncher : CurtainFront.KnownLauncher)
            : seen.Window != 0 && _coverage.IsQuestion(seen.Window) ? CurtainFront.Question
            : PlayniteInFront(seen) || seen.Process?.Id == Environment.ProcessId ? CurtainFront.NotInTheWay
            : CurtainFront.Other;

        // The only moment a starting game's icon can be read; a game with a cover never needs it.
        if (front == CurtainFront.Target && _state.Kind == CurtainKind.Launch && _cover.Source == CurtainCoverSource.Generated
            && Game.Name is { } game && seen.Process is { } running)
        {
            _covers.KeepIcon(game, running.Id);
        }

        string why = _state.StreamOver ? "the stream is over"
            : front == CurtainFront.Question ? "a window asks something (" + FrontName() + ")"
            : _state.Kind == CurtainKind.Connect && !PlayniteInFront(seen) ? "the running game is in front"
            : _state.Kind == CurtainKind.Close && Game.FollowedByPlaynite == true ? "Playnite is in front but never said the game stopped"
            : "the target is in front";
        CurtainKind kind = _state.Kind;
        CurtainPhase phase = _state.Phase;
        CurtainStep step = CurtainRule.Tick(_state, front, _time.GetUtcNow(), _timings);
        NoteStore(store, seen.Window, hide: step.Actions.HasFlag(CurtainActions.MinimizeFront));
        _questionInFront = front == CurtainFront.Question;
        Do(step, why);
        _questionInFront = false;

        if (phase != CurtainPhase.Hidden && _state.Phase == CurtainPhase.Hidden && front == CurtainFront.Target && PlayniteInFront(seen))
        {
            WatchPlaynite(seen);
        }

        // The curtain of a start (or of resuming) just left with the game in front: from now on its window is watched.
        if (phase != CurtainPhase.Hidden && _state.Phase == CurtainPhase.Hidden && front == CurtainFront.Target
            && kind is CurtainKind.Launch or CurtainKind.Connect && _gameFront is { } onScreen)
        {
            WatchGame(onScreen.Process, onScreen.Window);
            if (kind == CurtainKind.Launch && Game.Name is { Length: > 0 } name)
            {
                _targets.RememberName(onScreen.Process.Name, name);
            }
        }
    }

    /// <summary>Where the store is after this reading. Noted before the step is done: the question it may bring is about
    /// this store.</summary>
    private void NoteStore(CurtainLauncher? store, nint window, bool hide)
    {
        if (store is not { } launcher)
        {
            _live.StoreLeftFront();
        }
        else if (hide)
        {
            _live.StoreHidden(launcher, window);
        }
        else
        {
            _live.StoreInFront(launcher, window);
        }
    }

    /// <summary>A game restarts to apply its settings (D-CORTINA-JOGO-REINICIA): its window goes, the launcher shows for a
    /// moment and the same program comes back with a new window. The curtain leaves and the new window is watched.</summary>
    private bool CameBack(ForegroundWindow seen)
    {
        if (_state.Kind != CurtainKind.GameEnded || Game.Window is not { GoneAt: not null } gone || seen.Process is not { } back || seen.Window == 0
            || !string.Equals(back.Name, gone.Process.Name, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        _front = seen;
        Do(CurtainRule.End(_state), "the game came back");
        WatchGame(back, seen.Window);
        return true;
    }

    private void WatchPlaynite(ForegroundWindow front)
    {
        if (front.Process is not { } process || front.Window == 0 || !On
            || (_watchingPlaynite is not null && _playnite == (process, front.Window)))
        {
            return;
        }

        StopWatchingPlaynite();
        _playnite = (process, front.Window);
        _watchingPlaynite = _gameWatch.Watch(process, front.Window, PlayniteWindowGone);
    }

    private void StopWatchingPlaynite()
    {
        _watchingPlaynite?.Dispose();
        _watchingPlaynite = null;
    }

    /// <summary>Playnite's window went. With no game open and the gate there, that is the end of the stream, some seconds
    /// away. Ending the session from the overlay already has its curtain.</summary>
    private void PlayniteWindowGone()
    {
        if (!Streaming || !On || _live.Current.Ending is not null || Game.FollowedByPlaynite == true || WatchedGame is not null
            || _gateRunning?.Invoke() != true)
        {
            return;
        }

        StopWatchingPlaynite();
        _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CurtainGameGone, "Playnite's window gone, with no game open");
        _live.PlayniteLeft();
        Open(CurtainKind.PlayniteLeft);
    }

    private void WatchGame(ProcessIdentity process, nint window)
    {
        StopWatchingGame();
        if (!On || window == 0)
        {
            return;
        }

        _live.GameOnScreen(process, window);
        _watching = _gameWatch.Watch(process, window, GameWindowGone);
    }

    private void StopWatchingGame()
    {
        _live.GameUnwatched();
        _watching?.Dispose();
        _watching = null;
    }

    /// <summary>The window of the game went. Only the end of the game when something else is in front: a game that hides a
    /// window and keeps another one in front is still running.</summary>
    public void GameWindowGone()
    {
        if (!Streaming || !On || WatchedGame is not { } game)
        {
            return;
        }

        ForegroundWindow seen = _windows.GetForeground();
        if (seen.Process?.Id == game.Process.Id)
        {
            return;
        }

        _front = seen;
        _live.GameWindowGone(_time.GetUtcNow());
        StopWatchingGame();
        _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CurtainGameGone, "game window gone; in front: " + FrontName());
        ChooseCover(processId: 0);
        Open(CurtainKind.GameEnded);
    }

    /// <summary>One picture per transition: a curtain that is up never swaps the card of the game it shows.</summary>
    private void ChooseCover(int processId)
    {
        LiveGameFacts known = Game;
        if (!On || (IsActive && _state.Kind != CurtainKind.Connect && string.Equals(_coverGame, known.Name, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        _coverGame = known.Name;
        _cover = CurtainCover.Generated;
        if (known.Name is not { } game)
        {
            return;
        }

        string path = known.Cover is { } sent && string.Equals(sent.Game, game, StringComparison.OrdinalIgnoreCase) ? sent.Path : string.Empty;
        _cover = _covers.Pick(game, path, processId);
        string source = _cover.Source switch { CurtainCoverSource.Playnite => "playnite", CurtainCoverSource.Icon => "icone", _ => "gerada" };
        _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CurtainCover, "capa: " + source);
    }

    private void Open(CurtainKind kind)
    {
        if (On)
        {
            Do(CurtainRule.Open(_state, kind, _time.GetUtcNow(), _timings), "a new transition");
        }
    }

    private void Do(CurtainStep step, string why)
    {
        CurtainState before = _state;
        LiveStoreFacts? askedAbout = _asking;
        _state = step.State;
        _live.ScreenChanged(LiveScreens.Curtain, IsActive);
        CurtainActions actions = step.Actions;
        LendCursor(before);

        if (actions.HasFlag(CurtainActions.NoticeTimeout))
        {
            _log.Write(DiagnosticLevel.Warning, Area, DiagnosticEvents.CurtainTimedOut, "gave up waiting (" + before.Kind + "); in front: " + FrontName());
            _surface.NoticeTimeout();
        }

        if (actions.HasFlag(CurtainActions.FocusPlaynite))
        {
            bool asked = FocusPlaynite();

            // One line per transition: the first request, when the game left, was not enough.
            if (asked && before.PlayniteAskedAt is { } last && last == before.GameLeftAt)
            {
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CurtainPlayniteAsked, "asked Playnite to the front again; in front: " + FrontName());
            }
        }

        if (actions.HasFlag(CurtainActions.MinimizeFront))
        {
            MinimizeFront(newVisit: before.LauncherSince != _state.LauncherSince);
        }

        // Before any drawing: View() carries the question.
        if (actions.HasFlag(CurtainActions.ShowAttention))
        {
            // The one in front or, with none there, the last one hidden (QuietAsk).
            _asking = _live.Current.Store;
            _heldBefore = null;
            _log.Write(
                DiagnosticLevel.Info,
                Area,
                DiagnosticEvents.CurtainLauncher,
                "asking about " + _asking?.Launcher + (_state.QuietAsk ? " (hidden, no game yet)" : string.Empty));
        }
        else if (actions.HasFlag(CurtainActions.HideAttention) || _state.Phase != CurtainPhase.Attention)
        {
            _asking = null;
        }

        if (actions.HasFlag(CurtainActions.Show))
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CurtainShown, "shown (" + _state.Kind + ")");
            _surface.Show(View());
        }
        else if (actions.HasFlag(CurtainActions.UpdateContent))
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CurtainShown, "now " + _state.Kind);
            _surface.Update(View());
        }
        else if (actions.HasFlag(CurtainActions.ShowAttention)
            || (actions.HasFlag(CurtainActions.HideAttention) && !actions.HasFlag(CurtainActions.Hide) && !actions.HasFlag(CurtainActions.Retract)))
        {
            _surface.Update(View());
        }

        if (before.Phase == CurtainPhase.Retracted && _state.Phase != CurtainPhase.Retracted)
        {
            _surface.HideRetracted();
        }

        if (actions.HasFlag(CurtainActions.Retract))
        {
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.CurtainLauncher, "pulled back to show the launcher (A)");
            _surface.Hide();
            _surface.ShowRetracted();
        }

        // After the curtain is gone, so the store can take the focus.
        if (actions.HasFlag(CurtainActions.RestoreLauncher) && askedAbout is { } hidden)
        {
            RestoreLauncherAsync(hidden).Observe(_log, Area, "bring the launcher to the front");
        }

        if (actions.HasFlag(CurtainActions.Hide))
        {
            _log.Write(
                DiagnosticLevel.Info,
                Area,
                DiagnosticEvents.CurtainLeft,
                actions.HasFlag(CurtainActions.NoticeTimeout) ? "left after the limit" : "left: " + why);
            _surface.Hide();
        }
    }

    /// <summary>The curtain is on its way out meanwhile, and Windows may take 0.3 s (REF4).</summary>
    private async Task RestoreLauncherAsync(LiveStoreFacts hidden)
    {
        bool restored = await _curtainWindows.RestoreAsync(hidden.Window);

        // Still what the person asked to see: the stream may have ended, or another curtain come, before Windows answered.
        if (restored && _state.Phase == CurtainPhase.Retracted)
        {
            _live.StoreInFront(hidden.Launcher, hidden.Window);
        }

        _log.Write(
            DiagnosticLevel.Info,
            Area,
            DiagnosticEvents.CurtainLauncher,
            (restored ? "restored " : "could not restore ") + hidden.Launcher);
    }

    /// <summary>The controller does not reach a store's window or a question of Windows: the pointer the session hid shows
    /// while the person answers (D-LAUNCHER-SEM-MOUSE). It hides again when the store is left; after a question, which has
    /// no known end, at the next curtain.</summary>
    private void LendCursor(CurtainState before)
    {
        bool answering = _state.Phase == CurtainPhase.Retracted || (_state.Phase == CurtainPhase.Hidden && _questionInFront);
        if (answering && (before.Phase != CurtainPhase.Retracted || _state.Phase != CurtainPhase.Retracted))
        {
            if (_cursor?.Lend() == true)
            {
                _log.Write(DiagnosticLevel.Info, "cursor", DiagnosticEvents.CursorChanged, "cursor: shown while a window waits for the person");
            }
        }
        else if (!answering && _state.Phase != before.Phase && _cursor?.TakeBack() == true)
        {
            _log.Write(DiagnosticLevel.Info, "cursor", DiagnosticEvents.CursorChanged, "cursor: hidden again");
        }
    }

    /// <summary>The program name only (never the title, which can carry the user's name).</summary>
    private string FrontName() => _front?.Process?.Name ?? "none";

    private void MinimizeFront(bool newVisit)
    {
        if (_front is not { } front)
        {
            return;
        }

        bool done = _curtainWindows.Minimize(front.Window);

        // Windows hands the focus to whatever is next, not to Playnite (seen on the tablet, E23d).
        if (CurtainRule.TargetOf(_state.Kind) == CurtainTarget.Playnite && !CurtainRule.EndsSession(_state.Kind))
        {
            _ = FocusPlaynite();
        }

        // One line per visit: the window is asked again at every reading while it stays.
        if (newVisit)
        {
            _log.Write(
                DiagnosticLevel.Info,
                Area,
                DiagnosticEvents.CurtainLauncher,
                (done ? "minimized " : "could not minimize ") + _live.Current.Store?.Launcher);
        }
    }

    private void LogLauncherReport()
    {
        if (_report is { } report)
        {
            _report = null;
            _log.Write(DiagnosticLevel.Info, "launcher", DiagnosticEvents.LauncherGameReport, report.Line());
        }
    }

    private bool TargetInFront(CurtainTarget target, ForegroundWindow front)
    {
        if (target == CurtainTarget.None || front.Process is not { } process)
        {
            return false;
        }

        if (target == CurtainTarget.Playnite)
        {
            if (_state.Kind == CurtainKind.PlayniteLeft && _playnite is { } left && left.Process.Id == process.Id && left.Window != front.Window)
            {
                return false;
            }

            // Resuming a paused stream: the game is still in front and Playnite will not come (D-CORTINA-RETOMADA).
            if (_state.Kind == CurtainKind.Connect && ProfileApplied && !PlayniteInFront(front))
            {
                return GameInFront(process, front.Window);
            }

            // Closing: Playnite is in front but may still say the game is running (seen on the tablet, E23c).
            DateTimeOffset now = _time.GetUtcNow();
            if (_state.Kind is CurtainKind.Close or CurtainKind.GameEnded
                && ((Game.FollowedByPlaynite == true && CurtainRule.AwaitsStopped(_state, now, _timings)) || now - Game.StoppedAt < RunningScreenFade))
            {
                return false;
            }

            // Playnite's loading picture is a small window of the same program: the desktop still shows around it
            // (seen on the tablet, E23c). Full-screen Playnite is ready only when its window fills the screen.
            return PlayniteInFront(front)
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
            _gameFront = (process, window);
            return true;
        }

        if (_windowed?.Process != process.Id)
        {
            _windowed = (process.Id, _time.GetUtcNow());
        }

        bool stayed = _time.GetUtcNow() - _windowed.Value.Since >= WindowedGameGrace;
        _gameFront = stayed ? (process, window) : null;
        return stayed;
    }

    /// <summary>The notice's folder first; then what the extension's record says about the running game.</summary>
    private bool IsTheGame(int process) =>
        (Game.Folder is { } folder && _search.WindowedInFolder(folder).Any(found => found.Process.Id == process))
        || _targets.Resolve(_settings.Current)?.Game?.Process.Id == process;

    private IReadOnlyList<string> PlayniteNames()
    {
        IReadOnlyList<string> named = _settings.Current.Launcher.ProcessNames;
        return named.Count == 0 ? [DefaultPlaynite] : named;
    }

    private bool PlayniteInFront(ForegroundWindow front) =>
        front.Process is { } process && PlayniteNames().Contains(process.Name, StringComparer.OrdinalIgnoreCase);

    /// <returns>False when the last request is still running, or there is no Playnite to ask.</returns>
    private bool FocusPlaynite()
    {
        if (!_focusing.IsCompleted || _processes.FindByNames(PlayniteNames()) is not [var playnite, ..])
        {
            return false;
        }

        _focusing = _curtainWindows.FocusAsync(playnite);
        _focusing.Observe(_log, Area, "bring Playnite to the front");
        return true;
    }

    private CurtainView View()
    {
        // The session comes and goes with the device's card; everything between them is about a game.
        bool device = _state.Kind == CurtainKind.Connect || CurtainRule.EndsSession(_state.Kind);
        LiveSession known = _live.Current;
        return new(
            _state.Kind,
            known.Stream?.Device ?? string.Empty,
            known.Stream?.Profile,
            known.Game.Name,
            known.Game.Source,
            Steps(),
            _asking?.Launcher,
            device ? null : _cover,
            device ? _card : null);
    }

    private List<CurtainStepView> Steps()
    {
        CurtainStepView Step(CurtainStepText text, CurtainStepState state, string? argument = null) => new(text, state, argument);

        switch (_state.Kind)
        {
            case CurtainKind.Connect:
                return CurtainConnectSteps.For(_desired, ProfileApplied);
            case CurtainKind.Launch:
                return
                [
                    Step(CurtainStepText.PlayniteBehind, CurtainStepState.Done),
                    Step(CurtainStepText.WaitingGameWindow, CurtainStepState.Running),
                    Step(CurtainStepText.GameInFront, CurtainStepState.Pending),
                ];
            case CurtainKind.Close:
                return
                [
                    Step(CurtainStepText.CloseRequested, CurtainStepState.Done),
                    Step(CurtainStepText.GameClosed, CurtainStepState.Running),
                    Step(CurtainStepText.PlayniteInFront, CurtainStepState.Pending),
                ];
            case CurtainKind.GameEnded:
                return
                [
                    Step(CurtainStepText.GameClosed, CurtainStepState.Done),
                    Step(CurtainStepText.PlayniteInFront, CurtainStepState.Running),
                ];
            case CurtainKind.PlayniteLeft:
                return EndSessionSteps(Domain.Session.EndSessionStage.ClosingPlaynite, withGame: false);
            case CurtainKind.EndSession:
                LiveEnding? ending = _live.Current.Ending;
                return EndSessionSteps(ending?.Stage ?? Domain.Session.EndSessionStage.EndingStream, ending?.WithGame ?? false);
            default:
                return [Step(CurtainStepText.PlayniteInFront, CurtainStepState.Running)];
        }
    }

    private static List<CurtainStepView> EndSessionSteps(EndSessionStage stage, bool withGame)
    {
        List<CurtainStepView> steps = [];
        if (withGame)
        {
            steps.Add(stage == Domain.Session.EndSessionStage.ClosingGame
                ? new(CurtainStepText.ClosingGame, CurtainStepState.Running)
                : new(CurtainStepText.GameClosed, CurtainStepState.Done));
        }

        steps.Add(stage switch
        {
            Domain.Session.EndSessionStage.ClosingGame => new(CurtainStepText.ClosingPlaynite, CurtainStepState.Pending),
            Domain.Session.EndSessionStage.ClosingPlaynite => new(CurtainStepText.ClosingPlaynite, CurtainStepState.Running),
            _ => new(CurtainStepText.PlayniteClosed, CurtainStepState.Done),
        });
        steps.Add(new(CurtainStepText.EndingStream, stage == Domain.Session.EndSessionStage.EndingStream ? CurtainStepState.Running : CurtainStepState.Pending));
        return steps;
    }
}

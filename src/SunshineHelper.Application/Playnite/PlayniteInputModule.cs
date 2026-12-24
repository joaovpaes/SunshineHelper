using System.Text.Json.Nodes;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Playnite;

/// <summary>Where Playnite's window is, for the program that has the controller.</summary>
public enum PlaynitePlace
{
    /// <summary>The window no longer exists.</summary>
    Gone,

    /// <summary>The window in front belongs to Playnite.</summary>
    InFront,

    /// <summary>Another program is in front (this app too), or none is.</summary>
    Behind,
}

/// <summary>Tells the program that owns a window that it is, or is not, the active one.</summary>
public interface IPlayniteActivation
{
    /// <summary>Two window reads, no process looked up: cheap enough to repeat while a game is open (P13).</summary>
    PlaynitePlace Place(nint window);

    /// <summary>False when Windows did not deliver the message to any window.</summary>
    bool Activate(nint window);

    /// <summary>The opposite of <see cref="Activate"/>: the program stops taking the controller
    /// (D-OVERLAY-PLAYNITE-ENTRADA). False when Windows did not deliver the message to any window.</summary>
    bool Deactivate(nint window);
}

/// <summary>
/// Keeps who has the controller right between full-screen Playnite and the game (docs/adr/0035, addenda). Playnite marks
/// itself inactive when a game starts and ignores the controller until it is activated again. Two things go wrong, and
/// while the session is on this puts both right, telling Playnite what it is; it never moves the focus and changes
/// nothing on the PC (Revert only stops watching):
/// <list type="bullet">
/// <item>in front without an activation from Windows (a game that never took the screen), it looks as if the controller
/// had dropped (D-PLAYNITE-CONTROLE-SAIDA): it is told it is active a few moments after a game opens or closes;</item>
/// <item>behind the game, a window of its own (the progress of the library update) activates it, and the buttons meant
/// for the game start another one (D-JOGO-ABRE-SOZINHO): while a game is open and Playnite is not in front, it is told
/// again and again that it is not active, and that it is once it is back in front.</item>
/// </list>
/// </summary>
public sealed class PlayniteInputModule : IEnvironmentModule
{
    public const string ModuleId = "playnite-input";

    private const int CurrentPayloadVersion = 1;
    private const string Area = "playnite";

    /// <summary>A starting game takes a while to take the screen.</summary>
    private static readonly TimeSpan[] _afterOpen = [TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15)];

    /// <summary>Playnite waits a second before bringing its window back.</summary>
    private static readonly TimeSpan[] _afterClose = [TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5)];

    /// <summary>The pace the overlay already uses: starting a game by accident takes several presses.</summary>
    private static readonly TimeSpan _keepEvery = TimeSpan.FromMilliseconds(250);

    /// <summary>Looking for the window reads the process list, so it is not done at that pace (P13).</summary>
    private static readonly TimeSpan _findEvery = TimeSpan.FromSeconds(2);

    private readonly IPlayniteGameReader _game;
    private readonly IPlayniteWindowFinder _finder;
    private readonly Func<ForegroundWindow> _front;
    private readonly IPlayniteActivation _activation;
    private readonly ICurrentSettingsProvider _settings;
    private readonly TimeProvider _time;
    private readonly IDiagnosticLog _log;
    private readonly object _gate = new();
    private readonly List<ITimer> _pending = [];
    private IDisposable? _watch;
    private ITimer? _keep;
    private nint _window;
    private bool _quieted;
    private bool _open;

    public PlayniteInputModule(
        IPlayniteGameReader game,
        IPlayniteWindowFinder finder,
        Func<ForegroundWindow> front,
        IPlayniteActivation activation,
        ICurrentSettingsProvider settings,
        TimeProvider time,
        IDiagnosticLog log)
    {
        _game = game;
        _finder = finder;
        _front = front;
        _activation = activation;
        _settings = settings;
        _time = time;
        _log = log;
    }

    public string Id => ModuleId;

    public int Order => 10; // After the session backdrop (9): reverted first.

    public bool SurvivesReboot => false;

    public Task<ModuleSnapshot> CaptureAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new ModuleSnapshot { PayloadVersion = CurrentPayloadVersion, Payload = new JsonObject() });

    public Task<ApplyOutcome> ApplyAsync(DesiredEnvironment desired, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(desired);

        lock (_gate)
        {
            Stop();
            _open = _game.GameIsOpen();
            _watch = _game.Watch(() => SafeFire.Run(OnGameSignal, _log, Area, "read whether a game is open"));
            KeepWhileOpen(); // A stream resumed with the game already open.
        }

        return Task.FromResult(ApplyOutcome.Changed());
    }

    public Task<RevertOutcome> RevertAsync(ModuleSnapshot snapshot, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        lock (_gate)
        {
            Stop();
        }

        return Task.FromResult(RevertOutcome.Success());
    }

    private void Stop()
    {
        _watch?.Dispose();
        _watch = null;
        CancelPending();
        StopKeeping();
    }

    private void CancelPending()
    {
        foreach (ITimer timer in _pending)
        {
            timer.Dispose();
        }

        _pending.Clear();
    }

    private void OnGameSignal()
    {
        lock (_gate)
        {
            bool open = _game.GameIsOpen();
            if (_watch is null || open == _open)
            {
                return;
            }

            _open = open;
            CancelPending();
            KeepWhileOpen();
            foreach (TimeSpan delay in open ? _afterOpen : _afterClose)
            {
                _pending.Add(_time.CreateTimer(_ => SafeFire.Run(() => Tell(open), _log, Area, "tell Playnite that it is active"), null, delay, Timeout.InfiniteTimeSpan));
            }
        }
    }

    private void KeepWhileOpen()
    {
        StopKeeping();
        if (_open)
        {
            _keep = _time.CreateTimer(_ => SafeFire.Run(Keep, _log, Area, "keep Playnite quiet behind the game"), null, _keepEvery, Timeout.InfiniteTimeSpan);
        }
    }

    private void StopKeeping()
    {
        _keep?.Dispose();
        _keep = null;
        _window = 0;
        _quieted = false;
    }

    /// <summary>One turn: what Playnite is told follows where it is. Armed again at the end, so turns never overlap; after an
    /// error too, or Playnite would hear the controller for the rest of the game (D-LACO-PARA-NO-ERRO), but at the slow pace:
    /// an error that repeats must not fill the log.</summary>
    private void Keep()
    {
        lock (_gate)
        {
            if (_keep is null)
            {
                return;
            }

            TimeSpan next = _findEvery;
            try
            {
                PlaynitePlace place = FindPlace();
                TellByPlace(place);
                next = place == PlaynitePlace.Gone ? _findEvery : _keepEvery;
            }
            finally
            {
                _ = _keep.Change(next, Timeout.InfiniteTimeSpan);
            }
        }
    }

    private void TellByPlace(PlaynitePlace place)
    {
        if (place == PlaynitePlace.Behind)
        {
            bool sent = _activation.Deactivate(_window);
            if (sent && !_quieted)
            {
                _quieted = true;
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.PlayniteActivation, $"behind '{_front().Process?.Name ?? "none"}': told Playnite it is not active, and again while it stays there");
            }
        }
        else if (place == PlaynitePlace.InFront && _quieted)
        {
            // Also undoes a message that crossed with Windows' own when Playnite came to the front.
            _quieted = false;
            bool sent = _activation.Activate(_window);
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.PlayniteActivation, "back in front" + (sent ? ": told Playnite it is active" : ": Windows did not deliver the message"));
        }
    }

    /// <summary>Where Playnite is, looking its window up only when the known one is gone.</summary>
    private PlaynitePlace FindPlace()
    {
        PlaynitePlace place = _window == 0 ? PlaynitePlace.Gone : _activation.Place(_window);
        if (place != PlaynitePlace.Gone)
        {
            return place;
        }

        _window = _finder.MainWindow(PlayniteProcess.Names(_settings.Current));
        return _window == 0 ? PlaynitePlace.Gone : _activation.Place(_window);
    }

    private void Tell(bool open)
    {
        lock (_gate)
        {
            if (_watch is null)
            {
                return;
            }

            ForegroundWindow front = _front();
            string moment = open ? "game open" : "game closed";

            // The program name only (never the title, which can carry the user's name).
            if (front.Process is not { } process || !PlayniteProcess.Is(_settings.Current, process.Name))
            {
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.PlayniteActivation, moment + ": not sent; in front: " + (front.Process?.Name ?? "none"));
                return;
            }

            bool sent = _activation.Activate(front.Window);
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.PlayniteActivation, moment + (sent ? ": told Playnite it is active" : ": Windows did not deliver the message"));
        }
    }
}

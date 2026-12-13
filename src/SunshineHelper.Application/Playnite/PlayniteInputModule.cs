using System.Text.Json.Nodes;
using SunshineHelper.Application.Audio;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Playnite;

/// <summary>Tells the program that owns a window that it is the active one.</summary>
public interface IPlayniteActivation
{
    /// <summary>False when Windows did not deliver the message to any window.</summary>
    bool Activate(nint window);
}

/// <summary>
/// Gives the controller back to full-screen Playnite (D-PLAYNITE-CONTROLE-SAIDA; docs/adr/0035, addendum). Playnite
/// marks itself inactive when a game starts and ignores the controller until Windows activates it again; in front
/// without that activation (a game that never took the screen) it looks as if the controller had dropped. While the
/// session is on, a few moments after a game opens or closes, if Playnite is in front, this tells it so. It never
/// moves the focus and changes nothing on the PC: Revert only stops watching.
/// </summary>
public sealed class PlayniteInputModule : IEnvironmentModule
{
    public const string ModuleId = "playnite-input";

    private const int CurrentPayloadVersion = 1;
    private const string Area = "playnite";
    private const string DefaultPlaynite = "Playnite.FullscreenApp";

    /// <summary>A starting game takes a while to take the screen.</summary>
    private static readonly TimeSpan[] _afterOpen = [TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15)];

    /// <summary>Playnite waits a second before bringing its window back.</summary>
    private static readonly TimeSpan[] _afterClose = [TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5)];

    private readonly IPlayniteGameSignal _game;
    private readonly Func<ForegroundWindow> _front;
    private readonly IPlayniteActivation _activation;
    private readonly ICurrentSettingsProvider _settings;
    private readonly IFeatureFlags _flags;
    private readonly TimeProvider _time;
    private readonly IDiagnosticLog _log;
    private readonly object _gate = new();
    private readonly List<ITimer> _pending = [];
    private IDisposable? _watch;
    private bool _open;

    public PlayniteInputModule(
        IPlayniteGameSignal game,
        Func<ForegroundWindow> front,
        IPlayniteActivation activation,
        ICurrentSettingsProvider settings,
        IFeatureFlags flags,
        TimeProvider time,
        IDiagnosticLog log)
    {
        _game = game;
        _front = front;
        _activation = activation;
        _settings = settings;
        _flags = flags;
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

        if (!_flags.IsEnabled(FeatureCatalog.ReactivatePlayniteKey))
        {
            return Task.FromResult(ApplyOutcome.NothingToDo());
        }

        lock (_gate)
        {
            Stop();
            _open = _game.GameIsOpen();
            _watch = _game.Watch(OnGameSignal);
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
            foreach (TimeSpan delay in open ? _afterOpen : _afterClose)
            {
                _pending.Add(_time.CreateTimer(_ => Tell(open), null, delay, Timeout.InfiniteTimeSpan));
            }
        }
    }

    private void Tell(bool open)
    {
        lock (_gate)
        {
            if (_watch is null || !_flags.IsEnabled(FeatureCatalog.ReactivatePlayniteKey))
            {
                return;
            }

            ForegroundWindow front = _front();
            string moment = open ? "game open" : "game closed";

            // The program name only (never the title, which can carry the user's name).
            if (front.Process is not { } process || !IsPlaynite(process.Name))
            {
                _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.PlayniteActivation, moment + ": not sent; in front: " + (front.Process?.Name ?? "none"));
                return;
            }

            bool sent = _activation.Activate(front.Window);
            _log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.PlayniteActivation, moment + (sent ? ": told Playnite it is active" : ": Windows did not deliver the message"));
        }
    }

    private bool IsPlaynite(string name)
    {
        IReadOnlyList<string> named = _settings.Current.Launcher.ProcessNames;
        return named.Count == 0
            ? string.Equals(name, DefaultPlaynite, StringComparison.OrdinalIgnoreCase)
            : named.Contains(name, StringComparer.OrdinalIgnoreCase);
    }
}

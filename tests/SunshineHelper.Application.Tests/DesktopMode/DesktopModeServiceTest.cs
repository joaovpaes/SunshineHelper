using SunshineHelper.Application.DesktopMode;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.CloseGame;
using SunshineHelper.Application.Tests.DesktopWindows;
using SunshineHelper.Application.Tests.Pause;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.DesktopMode;

/// <summary>A stream with Playnite and a game open, and everything the desktop mode does written down in order.</summary>
public abstract class DesktopModeServiceTest : IDisposable
{
    private protected static readonly DateTimeOffset _start = new(2026, 12, 25, 10, 0, 0, TimeSpan.Zero);
    private protected readonly List<string> _did = [];
    private protected readonly FakeGameEnvironment _env = new();
    private protected readonly FakeProcessPauser _pauser = new();
    private protected readonly QuitFakes _fakes = new();
    private protected readonly FakeSessionSnapshotStore _session = new();
    private protected readonly TimerClock _time = new(_start.AddMinutes(30));
    private protected readonly ListDiagnosticLog _log = new();
    private protected readonly FakeCurrentSettingsProvider _settings = new(
        AppSettings.CreateDefault() with { Launcher = new LauncherSettings { ProcessNames = ["Playnite.FullscreenApp"] } });
    private protected readonly LiveSessionOwner _live;
    private protected readonly GamePauseService _pause;
    private protected readonly FakeDesktopWindowList _windows;
    private protected readonly FakeMinimizer _minimizer;
    private protected readonly DesktopModeService _service;
    private protected readonly ProcessIdentity _playnite;
    private protected readonly ProcessIdentity _game;
    private protected readonly ProcessIdentity _store;

    protected DesktopModeServiceTest()
    {
        _live = new LiveSessionOwner(_log);
        _session.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _start, [], "tv-4k", "Sala").WithState(SessionState.Applied));
        _pause = new GamePauseService(_env, _pauser, new FakeSessionSnapshotStore([]), _settings, new SessionStatusReader(_session), _time, _log, _env);
        _windows = new FakeDesktopWindowList(_env);
        _minimizer = new FakeMinimizer(_windows, _did, _pauser);
        _playnite = _env.Start(100, "Playnite.FullscreenApp", _start.AddSeconds(2));
        _game = _env.Start(200, "AlphaRecomp", _start.AddMinutes(1));
        _store = _env.Start(300, "Loja", _start.AddMinutes(2));
        Open(_game);
        Open(_playnite);
        Open(_store);
        _env.Focus(_game);
        _live.StreamStarting("Sala", "TV", curtain: true);
        _service = new DesktopModeService(new DesktopModeParts
        {
            Live = _live,
            Pause = _pause,
            List = _windows,
            Minimizer = _minimizer,
            Windows = _env,
            Focus = new FakeFocus(_env),
            Targets = new PauseTargetResolver(new GameNameResolver(_fakes.Source, _fakes.Lookup), _fakes.Search),
            Processes = _env,
            Covers = [new FakeCover("barra", _did), new FakeCover("fundo", _did)],
            Turn = async (work, cancellationToken) =>
            {
                _did.Add("vez");
                await work(cancellationToken);
            },
            Card = new FakeCard(_did),
            PlayniteReturned = () => _did.Add("Playnite ouve"),
            Settings = _settings,
            Time = _time,
            Log = _log,
        });
    }

    private protected static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _service.Dispose();
        _pause.Dispose();
        GC.SuppressFinalize(this);
    }

    private protected void Open(ProcessIdentity process, bool minimized = false) =>
        _windows.Windows.Add(new DesktopWindow(process.Id * 10, process.Name, process, Elevated: false, minimized));

    /// <summary>The time between two looks at the window in front.</summary>
    private protected void Look() => _time.Advance(DesktopModeService.LookEvery);

    internal sealed class FakeMinimizer(FakeDesktopWindowList windows, List<string> did, FakeProcessPauser pauser) : IWindowMinimizer
    {
        /// <summary>Windows that do not obey: of an administrator, for one.</summary>
        public HashSet<nint> Refuses { get; } = [];

        /// <summary>Something that happens meanwhile.</summary>
        public Action? OnMinimize { get; set; }

        public Task<bool> MinimizeAsync(nint window, CancellationToken cancellationToken)
        {
            OnMinimize?.Invoke();
            bool frozen = pauser.Calls.LastOrDefault(call => call.EndsWith(":" + (window / 10), StringComparison.Ordinal))?.StartsWith("suspend", StringComparison.Ordinal) == true;
            did.Add((frozen ? "congelada, não obedece: " : "minimiza ") + (window / 10));
            if (frozen || Refuses.Contains(window))
            {
                return Task.FromResult(false);
            }

            int at = windows.Windows.FindIndex(w => w.Handle == window);
            windows.Windows[at] = windows.Windows[at] with { Minimized = true };
            return Task.FromResult(true);
        }
    }

    private sealed class FakeFocus(FakeGameEnvironment env) : ICurtainWindows
    {
        public bool Minimize(nint window) => throw new NotSupportedException();

        public Task<bool> RestoreAsync(nint window) => throw new NotSupportedException();

        public Task<bool> FocusAsync(ProcessIdentity process) => Task.FromResult(env.Running.Contains(process) && env.BringToFront(process));
    }

    private sealed class FakeCover(string name, List<string> did) : ISessionCover
    {
        public Task UncoverAsync(CancellationToken cancellationToken)
        {
            did.Add("mostra " + name);
            return Task.CompletedTask;
        }

        public Task CoverAsync(CancellationToken cancellationToken)
        {
            did.Add("esconde " + name);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeCard(List<string> did) : IDesktopModeCard
    {
        public void Show() => did.Add("cartão");

        public void Hide() => did.Add("sem cartão");
    }
}

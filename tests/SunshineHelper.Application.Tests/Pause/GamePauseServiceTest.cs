using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.CloseGame;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Pause;

/// <summary>The base of the tests of <see cref="GamePauseService"/> that find the game by the window in front.</summary>
public abstract class GamePauseServiceTest : IDisposable
{
    private protected static readonly DateTimeOffset _sessionStart = new(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);
    private protected readonly FakeGameEnvironment _env = new();
    private protected readonly FakeProcessPauser _pauser = new();
    private protected readonly FakeSessionSnapshotStore _session = new();
    private protected readonly List<string> _order = [];
    private protected readonly FakeSessionSnapshotStore _paused;
    private protected readonly FakeTimeProvider _time = new(_sessionStart.AddMinutes(30));
    private protected readonly ListDiagnosticLog _log = new();
    private protected readonly FakeCurrentSettingsProvider _settings = new(Settings());
    private protected readonly GamePauseService _service;
    private protected readonly ProcessIdentity _playnite;
    private protected readonly ProcessIdentity _game;

    protected GamePauseServiceTest()
    {
        _paused = new FakeSessionSnapshotStore(_order);
        _pauser.Log = _order;
        _session.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _sessionStart, [], "tv-4k", "Sala").WithState(SessionState.Applied));
        _service = new GamePauseService(_env, _pauser, _paused, _settings, new SessionStatusReader(_session), _time, _log, _env);

        _playnite = _env.Start(100, "Playnite.FullscreenApp", _sessionStart.AddSeconds(2));
        _game = _env.Start(200, "AlphaRecomp", _sessionStart.AddMinutes(1));
        _env.Focus(_game);
    }

    private protected static AppSettings Settings() =>
        AppSettings.CreateDefault() with
        {
            Launcher = new LauncherSettings { ProcessNames = ["Playnite.FullscreenApp"] },
        };

    private protected static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _service.Dispose();
        GC.SuppressFinalize(this);
    }

    private protected Task<PauseResult> PauseAsync() => _service.PauseAsync(_env.Foreground, Token);

    private protected Task<ResumeResult> ResumeAsync() => _service.ResumeAsync("overlay closed", Token);
}

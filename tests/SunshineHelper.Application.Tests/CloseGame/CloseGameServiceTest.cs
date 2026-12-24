using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>The base of the tests of <see cref="CloseGameService"/> started by the combo: a stream is on and a game is in front.</summary>
public abstract class CloseGameServiceTest
{
    private protected static readonly DateTimeOffset _sessionStart = new(2026, 11, 27, 20, 0, 0, TimeSpan.Zero);
    private protected static readonly string[] _gameProtected = ["Charlie.exe"];
    private protected readonly FakeGameEnvironment _env = new();
    private protected readonly FakeSessionSnapshotStore _store = new();
    private protected readonly FakeTimeProvider _time = new(_sessionStart.AddMinutes(30));
    private protected readonly ListDiagnosticLog _log = new();
    private protected readonly FakeCurrentSettingsProvider _settings = new(Settings());
    private protected readonly LiveSessionOwner _live = new(NullDiagnosticLog.Instance);
    private protected readonly CloseGameService _service;
    private protected readonly ProcessIdentity _playnite;
    private protected readonly ProcessIdentity _game;

    protected CloseGameServiceTest()
    {
        _store.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _sessionStart, [], "tv-4k", "Sala").WithState(SessionState.Applied));
        _service = new CloseGameService(_env, _env, _settings, new SessionStatusReader(_store), _live, _time, _log, _env);

        _playnite = _env.Start(100, "Playnite.FullscreenApp", _sessionStart.AddSeconds(2));
        _game = _env.Start(200, "Charlie", _sessionStart.AddMinutes(1));
        _env.Focus(_game);
    }

    private protected static AppSettings Settings(bool enabled = true, bool force = false, bool returnToLauncher = true, string[]? launcher = null, string[]? protectedNames = null) =>
        AppSettings.CreateDefault() with
        {
            Launcher = new LauncherSettings { ProcessNames = launcher ?? ["Playnite.FullscreenApp"] },
            Controller = new ControllerSettings
            {
                CloseGame = new CloseGameSettings
                {
                    Enabled = enabled,
                    ForceWithoutConfirm = force,
                    ReturnToLauncher = returnToLauncher,
                    PoliteTimeoutMs = 5000,
                    ProtectedNames = protectedNames ?? [],
                },
            },
        };

    private protected Task<CloseGameOutcome> HoldAsync() => _service.HandleComboAsync(TestContext.Current.CancellationToken);

    private protected void Advance(TimeSpan by) => _time.Now += by;

    private protected Task<string?> WatchAsync() => _service.WatchLateExitAsync(TestContext.Current.CancellationToken);
}

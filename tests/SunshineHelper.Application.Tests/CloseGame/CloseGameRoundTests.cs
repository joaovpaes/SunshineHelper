using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.Pause;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>
/// The close-game combo with the game paused by the overlay (adr0019-pr-i1-pausa-2, step 4):
/// the game runs again before it is asked to close, since a frozen game cannot answer.
/// </summary>
public sealed class CloseGameRoundTests : IDisposable
{
    private static readonly DateTimeOffset _sessionStart = new(2026, 12, 8, 20, 0, 0, TimeSpan.Zero);

    private readonly FakeGameEnvironment _env = new();
    private readonly OrderedPauser _pauser;
    private readonly FakeSessionSnapshotStore _session = new();
    private readonly FakeSessionSnapshotStore _paused = new();
    private readonly FakeTimeProvider _time = new(_sessionStart.AddMinutes(30));
    private readonly ListDiagnosticLog _log = new();
    private readonly FakeCurrentSettingsProvider _settings;
    private readonly GamePauseService _pause;
    private readonly CloseGameService _close;
    private readonly ProcessIdentity _game;

    public CloseGameRoundTests()
    {
        _pauser = new OrderedPauser(_env.Calls);
        _settings = new FakeCurrentSettingsProvider(AppSettings.CreateDefault() with
        {
            Launcher = new LauncherSettings { ProcessNames = ["Playnite.FullscreenApp"] },
            Controller = new ControllerSettings
            {
                Overlay = new OverlaySettings { PauseGame = true },
                CloseGame = new CloseGameSettings { Enabled = true, PoliteTimeoutMs = 5000 },
            },
        });
        _session.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _sessionStart, [], "tv-4k", "Sala").WithState(SessionState.Applied));
        var status = new SessionStatusReader(_session);
        _pause = new GamePauseService(_env, _pauser, _paused, _settings, status, _time, _log, _env);
        _close = new CloseGameService(_env, _env, _settings, status, _time, _log, _env);

        _env.Start(100, "Playnite.FullscreenApp", _sessionStart.AddSeconds(2));
        _game = _env.Start(200, "Hades2", _sessionStart.AddMinutes(1));
        _env.Focus(_game);
    }

    public void Dispose() => _pause.Dispose();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Jogo_pausado_volta_antes_do_pedido_de_fechar()
    {
        (await _pause.PauseAsync(_env.Foreground, Token)).ShouldBe(PauseResult.Paused);
        _env.ClosesPolitely.Add(_game.Id);
        _env.Calls.Clear();

        CloseGameOutcome outcome = await CloseGameRound.RunAsync(_pause, _close, Token);

        outcome.Result.ShouldBe(CloseGameResult.Closed);
        _pause.IsPaused.ShouldBeFalse();
        int resumed = _env.Calls.IndexOf("resume:200");
        int asked = _env.Calls.FindIndex(call => call.StartsWith("closeWindow:200:", StringComparison.Ordinal));
        resumed.ShouldBeGreaterThanOrEqualTo(0);
        asked.ShouldBeGreaterThan(resumed);
    }

    [Fact]
    public async Task Sem_jogo_pausado_so_pede_para_fechar()
    {
        _env.ClosesPolitely.Add(_game.Id);

        CloseGameOutcome outcome = await CloseGameRound.RunAsync(_pause, _close, Token);

        outcome.Result.ShouldBe(CloseGameResult.Closed);
        _env.Calls.ShouldNotContain(call => call.StartsWith("resume:", StringComparison.Ordinal));
    }

    /// <summary>Writes freezing and unfreezing in the same list as the window calls, to check the order.</summary>
    private sealed class OrderedPauser(List<string> calls) : IProcessPauser
    {
        public ProcessPauseResult Freeze(ProcessIdentity process)
        {
            calls.Add("suspend:" + process.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return ProcessPauseResult.Done;
        }

        public ProcessPauseResult Unfreeze(ProcessIdentity process)
        {
            calls.Add("resume:" + process.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return ProcessPauseResult.Done;
        }
    }
}

using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>The base of the tests of a game that does not leave (CE1, addendum 14 of docs/adr/0016-fechar-jogo-pelo-controle.md):
/// a stream is on, the game runs from the folder Playnite told, and the switch is on.</summary>
public abstract class StuckGameTest
{
    private protected const string Folder = @"D:\Games\Delta";
    private protected static readonly DateTimeOffset _streamStart = new(2026, 12, 23, 8, 0, 0, TimeSpan.Zero);
    private protected readonly FakeGameEnvironment _env = new();
    private protected readonly QuitFakes _fakes = new();
    private protected readonly FakeTimeProvider _time = new(_streamStart.AddMinutes(37));
    private protected readonly ListDiagnosticLog _log = new();
    private protected readonly LiveSessionOwner _live = new(NullDiagnosticLog.Instance);
    private protected readonly FakeSessionSnapshotStore _store = new();
    private protected readonly FakeCurrentSettingsProvider _settings;
    private protected readonly SteppedWaits _waits;
    private protected readonly LeavingGameWait _leaving;
    private protected readonly ProcessIdentity _game;
    private protected ProcessIdentity? _frozen;

    protected StuckGameTest()
    {
        _settings = new FakeCurrentSettingsProvider(Settings());
        _waits = new SteppedWaits(_env, _time);
        _env.Waits = _waits;
        _leaving = new LeavingGameWait(_env, _env, _env, _fakes.Search, _settings, _live, () => _frozen, _time, _log);
        _store.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _streamStart, [], "tv-4k", "Sala").WithState(SessionState.Applied));

        _live.StreamStarting("Tablet", "Sofá", curtain: true);
        _live.GameStarting("Delta", "Steam", Folder, string.Empty);
        _env.Start(100, "Playnite.FullscreenApp", _streamStart.AddSeconds(2));
        _game = _env.Start(900, "delta-shipping", _streamStart.AddMinutes(1));
        _fakes.Record(Folder);
        InFolder(_game);
        _env.Focus(_game);
    }

    private protected static AppSettings Settings(bool on = true, bool force = false, string[]? protectedNames = null) =>
        AppSettings.CreateDefault() with
        {
            Launcher = new LauncherSettings { ProcessNames = ["Playnite.FullscreenApp"] },
            Features = new FeatureSettings().With(FeatureCatalog.EndStuckGameKey, on),
            Controller = new ControllerSettings
            {
                CloseGame = new CloseGameSettings { Enabled = true, ForceWithoutConfirm = force, PoliteTimeoutMs = 5000, ProtectedNames = protectedNames ?? [] },
            },
        };

    private protected bool GameRuns => _env.Running.Contains(_game);

    private protected int Kills => _env.Calls.Count(call => call.StartsWith("kill", StringComparison.Ordinal) || call.StartsWith("task:kill", StringComparison.Ordinal));

    /// <summary>What the search by folder says of a program, with a window or not.</summary>
    private protected void InFolder(ProcessIdentity process, bool window = true, bool elevated = false)
    {
        _fakes.Search.InFolder.RemoveAll(found => found.Process == process);
        _fakes.Search.InFolder.Add(new FoundProcess(process, window ? process.Id * 10 : 0, elevated));
    }

    /// <summary>The window of the game goes, and the program stays.</summary>
    private protected void WindowGoes()
    {
        _env.WithoutWindow.Add(_game.Id);
        InFolder(_game, window: false);
    }

    private protected void WindowComesBack()
    {
        _env.WithoutWindow.Remove(_game.Id);
        InFolder(_game);
    }

    /// <summary>The game does as asked, but only as far as its window: the program stays (D-FECHAR-SEM-JANELA).</summary>
    private protected void HidesItsWindowWhenAsked() => _env.OnCloseWindow = WindowGoes;

    /// <summary>What <paramref name="work"/> says. It must end without the clock moving any more; only what comes after it may still
    /// be on its way, on another thread.</summary>
    private protected static Task<T> Over<T>(Task<T> work) => work.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
}

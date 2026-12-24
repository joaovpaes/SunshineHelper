using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.CloseGame;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Pause;

/// <summary>The base of the tests of <see cref="GamePauseService"/> that find the game through Playnite.</summary>
public abstract class GamePauseServiceTargetTest : IDisposable
{
    private protected const string Folder = @"D:\Games\Alpha";
    private protected static readonly DateTimeOffset _sessionStart = new(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);
    private protected readonly FakeGameEnvironment _env = new();
    private protected readonly FakeProcessPauser _pauser = new();
    private protected readonly FakeSessionSnapshotStore _session = new();
    private protected readonly FakeSessionSnapshotStore _paused = new();
    private protected readonly FakeTimeProvider _time = new(_sessionStart.AddMinutes(30));
    private protected readonly ListDiagnosticLog _log = new();
    private protected readonly FakeCurrentSettingsProvider _settings;
    private protected readonly Source _source = new();
    private protected readonly Lookup _lookup = new();
    private protected readonly Search _search = new();
    private protected readonly PauseTargetResolver _targets;
    private protected readonly GamePauseService _service;
    private protected readonly ProcessIdentity _playnite;
    private protected readonly ProcessIdentity _front;
    private protected readonly ProcessIdentity _game;

    protected GamePauseServiceTargetTest()
    {
        _settings = new FakeCurrentSettingsProvider(
            AppSettings.CreateDefault() with
            {
                Launcher = new LauncherSettings { ProcessNames = ["Playnite.FullscreenApp"] },
                Controller = new ControllerSettings { Overlay = new OverlaySettings() },
            });
        _session.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _sessionStart, [], "tv-4k", "Sala").WithState(SessionState.Applied));
        _targets = new PauseTargetResolver(new GameNameResolver(_source, _lookup), _search);
        _service = new GamePauseService(_env, _pauser, _paused, _settings, new SessionStatusReader(_session), _time, _log, _env, _targets);

        _playnite = _env.Start(100, "Playnite.FullscreenApp", _sessionStart.AddSeconds(2));
        _front = _env.Start(300, "Discord", _sessionStart.AddHours(-2));
        // The game was open before the stream began: Playnite still points at it.
        _game = _env.Start(200, "AlphaRecomp", _sessionStart.AddHours(-1));
        _env.Focus(_front);

        _source.Text = "{ \"schemaVersion\": 1, \"name\": \"Alpha\", \"processId\": 200, \"installDirectory\": \""
            + Folder.Replace("\\", "\\\\", StringComparison.Ordinal) + "\", \"startedAt\": \"2026-11-29T09:00:00Z\" }";
        _lookup.Running[200] = "AlphaRecomp";
        _search.ById[200] = new FoundProcess(_game, 2000, Elevated: false);
    }

    private protected static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _service.Dispose();
        GC.SuppressFinalize(this);
    }

    private protected sealed class Source : IPlayniteGameReader
    {
        public string? Text { get; set; }

        public PlayniteGameRecord? GameThatMayBeOpen() => PlayniteGameRecord.TryParse(Text);

        /// <summary>The pause never asks whether a game is open: the one left behind counts too.</summary>
        public bool GameIsOpen() => throw new NotSupportedException();

        public IDisposable Watch(Action changed) => throw new NotSupportedException();
    }

    private protected sealed class Lookup : IGameProcessLookup
    {
        public Dictionary<int, string> Running { get; } = [];

        public string? NameOfProcess(int processId, DateTimeOffset startedNoLaterThan) =>
            Running.TryGetValue(processId, out string? name) ? name : null;

        public IReadOnlyList<string> ExecutablePathsOf(string processName) => [];
    }

    private protected sealed class Search : IGameProcessSearch
    {
        public Dictionary<int, FoundProcess> ById { get; } = [];

        public List<FoundProcess> InFolder { get; } = [];

        public FoundProcess? Find(int processId) => ById.GetValueOrDefault(processId);

        public IReadOnlyList<FoundProcess> WindowedInFolder(string folder) => folder == Folder ? InFolder : [];

        public IReadOnlyList<FoundProcess> WindowedDescendantsOf(int processId) => [];

        public List<FoundProcess> Launchers { get; } = [];

        public IReadOnlyList<FoundProcess> ByName(IReadOnlyList<string> processNames) =>
            [.. Launchers.Where(found => processNames.Contains(found.Process.Name, StringComparer.OrdinalIgnoreCase))];
    }
}

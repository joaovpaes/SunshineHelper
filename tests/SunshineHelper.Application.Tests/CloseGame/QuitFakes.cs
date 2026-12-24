using SunshineHelper.Application.Channel;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>Playnite's record, and the process search, for <see cref="QuitGameCloser"/>.</summary>
internal sealed class QuitFakes
{
    public FakeSource Source { get; } = new();

    public FakeSearch Search { get; } = new();

    public FakeLookup Lookup { get; } = new();

    public void Record(string folder, int processId = 0) =>
        Source.Text = "{ \"schemaVersion\": 1, \"name\": \"Delta\", \"processId\": " + processId + ", \"installDirectory\": \""
            + folder.Replace("\\", "\\\\", StringComparison.Ordinal) + "\", \"startedAt\": \"2026-12-09T20:01:00Z\" }";

    public QuitGameCloser NewCloser(
        FakeGameEnvironment env, ICurrentSettingsProvider settings, LiveSessionOwner? live = null, TimeProvider? time = null, LeavingGameWait? leaving = null) =>
        new(
            new PauseTargetResolver(new GameNameResolver(Source, new FakeLookup()), Search),
            env,
            env,
            env,
            settings,
            live ?? new LiveSessionOwner(NullDiagnosticLog.Instance),
            time,
            leaving: leaving);

    internal sealed class FakeSource : IPlayniteGameReader
    {
        public string? Text { get; set; }

        public PlayniteGameRecord? GameThatMayBeOpen() => PlayniteGameRecord.TryParse(Text);

        /// <summary>Whoever looks for the game never asks whether a game is open: the one left behind counts too.</summary>
        public bool GameIsOpen() => throw new NotSupportedException();

        public IDisposable Watch(Action changed) => throw new NotSupportedException();
    }

    internal sealed class FakeLookup : IGameProcessLookup
    {
        public Dictionary<int, string> Running { get; } = [];

        public string? NameOfProcess(int processId, DateTimeOffset startedNoLaterThan) => Running.GetValueOrDefault(processId);

        public IReadOnlyList<string> ExecutablePathsOf(string processName) => [];
    }

    internal sealed class FakeSearch : IGameProcessSearch
    {
        public List<FoundProcess> InFolder { get; } = [];

        public Dictionary<int, FoundProcess> ById { get; } = [];

        public FoundProcess? Find(int processId) => ById.GetValueOrDefault(processId);

        /// <summary>The folders asked about, in order.</summary>
        public List<string> Folders { get; } = [];

        public IReadOnlyList<FoundProcess> WindowedInFolder(string folder)
        {
            Folders.Add(folder);
            return InFolder;
        }

        public IReadOnlyList<FoundProcess> WindowedDescendantsOf(int processId) => [];

        public IReadOnlyList<FoundProcess> ByName(IReadOnlyList<string> processNames) => [];
    }
}

using SunshineHelper.Application.Channel;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Domain.Features;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>Playnite's record, the process search and the switch, for <see cref="QuitGameCloser"/>.</summary>
internal sealed class QuitFakes
{
    public FakeSource Source { get; } = new();

    public FakeSearch Search { get; } = new();

    public FakeFlags Flags { get; } = new();

    public void Record(string folder) =>
        Source.Text = "{ \"schemaVersion\": 1, \"name\": \"Delta\", \"processId\": 0, \"installDirectory\": \""
            + folder.Replace("\\", "\\\\", StringComparison.Ordinal) + "\", \"startedAt\": \"2026-12-09T20:01:00Z\" }";

    public QuitGameCloser NewCloser(FakeGameEnvironment env, ICurrentSettingsProvider settings) =>
        new(new PauseTargetResolver(new GameNameResolver(Source, new FakeLookup()), Search), env, env, env, Flags, settings);

    internal sealed class FakeSource : IPlayniteGameSource
    {
        public string? Text { get; set; }

        public string? Read() => Text;
    }

    internal sealed class FakeLookup : IGameProcessLookup
    {
        public string? NameOfProcess(int processId, DateTimeOffset startedNoLaterThan) => null;

        public IReadOnlyList<string> ExecutablePathsOf(string processName) => [];
    }

    internal sealed class FakeSearch : IGameProcessSearch
    {
        public List<FoundProcess> InFolder { get; } = [];

        public FoundProcess? Find(int processId) => null;

        public IReadOnlyList<FoundProcess> WindowedInFolder(string folder) => InFolder;

        public IReadOnlyList<FoundProcess> WindowedDescendantsOf(int processId) => [];

        public IReadOnlyList<FoundProcess> ByName(IReadOnlyList<string> processNames) => [];
    }

    internal sealed class FakeFlags : IFeatureFlags
    {
        public bool On { get; set; }

        public bool IsEnabled(string key) => On && key == FeatureCatalog.CloseGameOnQuitKey;
    }
}

using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.Controller;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>The programs opened in the stream that keep it open after Playnite closed (CE3, D-ENCERRAR-NAO-TERMINA).</summary>
public sealed class StreamLeftoversTests
{
    private static readonly DateTimeOffset _start = new(2026, 12, 23, 11, 47, 17, TimeSpan.Zero);

    private readonly FakeGameEnvironment _env = new();
    private readonly FakePlaynite _playnite = new();
    private readonly ManualTimeProvider _time = new();
    private readonly ListDiagnosticLog _log = new();
    private readonly FakeGroup _group;
    private readonly StreamLeftovers _leftovers;
    private readonly FakeCurrentSettingsProvider _settings;
    private Action<TimeSpan>? _onDelay;

    public StreamLeftoversTests()
    {
        _group = new FakeGroup(_env);
        AppSettings settings = AppSettings.CreateDefault() with
        {
            Features = new FeatureSettings().With(FeatureCatalog.EndLeftoversKey, true),
            Controller = new ControllerSettings { CloseGame = new CloseGameSettings { ProtectedNames = ["protegido"] } },
        };
        long began = _time.GetTimestamp();
        _leftovers = new StreamLeftovers(
            _group,
            _playnite,
            _env,
            _settings = new FakeCurrentSettingsProvider(settings),
            _time,
            (wait, _) =>
            {
                _time.AdvanceMilliseconds((int)wait.TotalMilliseconds);
                _onDelay?.Invoke(_time.GetElapsedTime(began));
                LeaveWhenEmpty();
                return Task.CompletedTask;
            },
            _log);
    }

    /// <summary>The gate leaves by itself once nobody else is in the group.</summary>
    private void LeaveWhenEmpty() => _playnite.Gate = _env.Running.Count > 0;

    private ProcessIdentity Open(int id, string name, bool window = true, bool closes = false)
    {
        ProcessIdentity process = _env.Start(id, name, _start);
        if (!window)
        {
            _env.WithoutWindow.Add(id);
        }

        if (closes)
        {
            _env.ClosesPolitely.Add(id);
        }

        return process;
    }

    private Task<StreamLeftoversResult> CloseAsync() => _leftovers.CloseAsync(TestContext.Current.CancellationToken);

    private TimeSpan Elapsed(long since) => _time.GetElapsedTime(since);

    [Fact]
    public async Task Nobody_left_ends_at_once_and_writes_nothing()
    {
        LeaveWhenEmpty();

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.Gone);

        _log.Coded.ShouldBeEmpty();
    }

    // 2026-12-23: Battle.net closed 0.8 s after it was asked; the stream had waited 37 s for the person.
    [Fact]
    public async Task A_store_that_obeys_is_only_asked()
    {
        Open(5604, "Battle.net", closes: true);

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.Gone);

        _env.Calls.ShouldBe(["closeWindow:5604:56040"]);
    }

    [Fact]
    public async Task A_store_that_stays_is_ended_after_15_s_with_what_it_left_behind()
    {
        Open(5604, "Battle.net");
        Open(27856, "Agent", window: false);
        long started = _time.GetTimestamp();

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.Gone);

        _env.Calls.ShouldBe(["closeWindow:5604:56040", "killOne:5604", "killOne:27856"]);
        Elapsed(started).ShouldBeInRange(TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(16));
    }

    [Fact]
    public async Task Another_program_with_a_window_is_never_ended_alone()
    {
        ProcessIdentity editor = Open(700, "editor");
        Open(5604, "Battle.net");

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.NeedsPerson);

        _env.Running.ShouldContain(editor);
        _env.Calls.ShouldNotContain(call => call.StartsWith("kill", StringComparison.Ordinal));
    }

    [Fact]
    public async Task What_the_person_protected_is_not_even_asked()
    {
        Open(701, "protegido", window: false);

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.NeedsPerson);

        _env.Calls.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("jogo-admin", true)]
    [InlineData("explorer", false)]
    public async Task What_the_app_cannot_or_must_not_close_is_left_alone(string name, bool elevated)
    {
        ProcessIdentity process = Open(702, name);
        if (elevated)
        {
            _group.Elevated.Add(process.Id);
        }

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.Held);

        _env.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task One_that_survives_being_ended_does_not_hold_the_app()
    {
        Open(5604, "Battle.net");
        _env.Unkillable.Add(5604);
        long started = _time.GetTimestamp();

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.Held);

        _env.Calls.Count(call => call == "killOne:5604").ShouldBe(1);
        Elapsed(started).ShouldBeLessThan(TimeSpan.FromSeconds(21));
    }

    [Fact]
    public async Task A_store_that_opens_another_program_meanwhile_is_followed()
    {
        Open(5604, "Battle.net", closes: true);
        bool opened = false;
        _onDelay = elapsed =>
        {
            if (!opened)
            {
                opened = true;
                Open(5700, "Battle.net", closes: true);
            }
        };

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.Gone);

        _env.Calls.ShouldBe(["closeWindow:5604:56040", "closeWindow:5700:57000"]);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 3)]
    public async Task A_gate_that_does_not_answer_changes_nothing(bool hears, int seconds)
    {
        Open(5604, "Battle.net");
        _group.Hears = hears;
        _group.Answers = false;
        long started = _time.GetTimestamp();

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.NoAnswer);

        Elapsed(started).ShouldBe(TimeSpan.FromSeconds(seconds));
        _env.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task The_log_names_who_held_the_stream_once()
    {
        Open(5604, "Battle.net");
        Open(5605, "Battle.net", window: false);
        Open(27856, "Agent", window: false);

        await CloseAsync();

        _log.Coded.ShouldBe(
        [
            (DiagnosticEvents.StreamHeld, DiagnosticLevel.Info, "still open in the stream after Playnite closed: 'Battle.net' x2, 'Agent'"),
            (DiagnosticEvents.StreamLeftoverEnded, DiagnosticLevel.Warning, "ended 'Battle.net': it did not close within 15 s"),
            (DiagnosticEvents.StreamLeftoverEnded, DiagnosticLevel.Warning, "ended 'Battle.net': it did not close within 15 s"),
            (DiagnosticEvents.StreamLeftoverEnded, DiagnosticLevel.Warning, "ended 'Agent': it did not close within 15 s"),
        ]);
    }

    // The way in: "End session" itself.
    [Theory]
    [InlineData(true, 0, "nobody holds the stream and the gate left")]
    [InlineData(false, 1, "the gate was told")]
    public async Task End_session_closes_what_is_left_only_with_the_switch_on(bool on, int released, string line)
    {
        Open(5604, "Battle.net", closes: true);
        _settings.Current = _settings.Current with { Features = new FeatureSettings().With(FeatureCatalog.EndLeftoversKey, on) };

        (await EndSessionAsync()).Result.ShouldBe(EndSessionResult.Ended);

        _env.Calls.Contains("closeWindow:5604:56040").ShouldBe(on);
        _playnite.Released.ShouldBe(released);
        _log.Coded[^1].ShouldBe((DiagnosticEvents.EndSessionDone, DiagnosticLevel.Info, "Playnite closed in 0 ms; " + line));
    }

    [Fact]
    public async Task What_could_not_be_closed_lets_the_gate_go_and_the_log_says_so()
    {
        Open(700, "editor");

        await EndSessionAsync();

        _playnite.Released.ShouldBe(1);
        _log.Coded[^1].Message.ShouldEndWith("the gate was told; what was left: NeedsPerson");
    }

    private Task<EndSessionOutcome> EndSessionAsync()
    {
        var store = new FakeSessionSnapshotStore
        {
            Content = SessionSnapshotSerializer.Serialize(
                SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _start, [], "tv-4k", "Sala").WithState(SessionState.Applied)),
        };
        var service = new EndSessionService(
            new QuitFakes().NewCloser(_env, _settings),
            _playnite,
            new FakeSignal(),
            new SessionStatusReader(store),
            _time,
            (_, _) => Task.CompletedTask,
            _log,
            _leftovers);
        return service.EndAsync(TestContext.Current.CancellationToken);
    }

    private sealed class FakeGroup(FakeGameEnvironment env) : IStreamGroup
    {
        public bool Hears { get; set; } = true;

        public bool Answers { get; set; } = true;

        public HashSet<int> Elevated { get; } = [];

        public bool Ask() => Hears;

        public IReadOnlyList<StreamGroupMember>? Read() => Answers
            ? [.. env.Running.Select(process => new StreamGroupMember(process, env.WithoutWindow.Contains(process.Id) ? 0 : process.Id * 10, Elevated.Contains(process.Id)))]
            : null;
    }
}

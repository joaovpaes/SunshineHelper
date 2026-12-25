using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>The programs opened in the stream that keep it open after Playnite closed (CE3, D-ENCERRAR-NAO-TERMINA).</summary>
public sealed class StreamLeftoversTests
{
    private static readonly DateTimeOffset _start = new(2026, 12, 23, 11, 47, 17, TimeSpan.Zero);

    private readonly FakeGameEnvironment _env = new();
    private readonly FakePlaynite _playnite = new();
    private readonly FakeTimeProvider _time = new(_start.AddMinutes(2));
    private readonly ListDiagnosticLog _log = new();
    private readonly LiveSessionOwner _live = new(new ListDiagnosticLog());
    private readonly FakeGroup _group;
    private readonly StreamLeftovers _leftovers;
    private readonly FakeCurrentSettingsProvider _settings;
    private readonly List<string> _holders = [];
    private readonly List<EndSessionStage> _stages = [];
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
            _live,
            name => name == "delta-shipping" ? "Delta" : name,
            _time,
            (wait, _) =>
            {
                _time.Now += wait;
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

    private LiveHolder? Holder => _live.Current.Ending?.HeldBy;

    private Task<StreamLeftoversResult> CloseAsync() =>
        _leftovers.CloseAsync(() => _holders.Add(Holder?.Name ?? "nobody"), TestContext.Current.CancellationToken);

    /// <summary>"End session" is under its curtain, which is where the person is asked.</summary>
    private void Covered()
    {
        _live.StreamStarting("Tablet", "Sofá", curtain: true);
        _live.EndingReached(EndSessionStage.ClosingPlaynite);
        _live.ScreenChanged(LiveScreens.Curtain, shown: true);
    }

    /// <summary>Runs once, at the first look after <paramref name="seconds"/>.</summary>
    private void After(double seconds, Action what)
    {
        Action<TimeSpan>? before = _onDelay;
        bool done = false;
        _onDelay = elapsed =>
        {
            before?.Invoke(elapsed);
            if (!done && elapsed >= TimeSpan.FromSeconds(seconds))
            {
                done = true;
                what();
            }
        };
    }

    private int[] Ended() => [.. _env.Calls.Where(call => call.StartsWith("killOne:", StringComparison.Ordinal)).Select(call => int.Parse(call[8..], System.Globalization.CultureInfo.InvariantCulture))];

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

    // CE3b: the question.
    [Fact]
    public async Task At_15_s_the_person_is_asked_about_the_program_with_a_window_and_has_30_s()
    {
        Covered();
        ProcessIdentity editor = Open(700, "editor");
        DateTimeOffset asked = _time.Now.AddSeconds(15);
        LiveHolder? early = null;
        LiveHolder? shown = null;
        After(14.5, () => early = Holder);
        After(15.25, () => shown = Holder);

        await CloseAsync();

        early.ShouldBe(new LiveHolder(editor, "editor"));
        shown.ShouldBe(new LiveHolder(editor, "editor", Question: new LiveGameQuestion(GameQuestion.HoldsStream, asked.AddSeconds(30))));
    }

    [Fact]
    public async Task End_it_now_ends_what_was_asked_about_and_then_the_store()
    {
        Covered();
        Open(5604, "Battle.net");
        Open(700, "editor");
        Open(701, "protegido", window: false);
        After(20, () => Ended().ShouldBeEmpty("nobody is ended while the question is up"));
        After(21, () => _leftovers.Answer(GameAnswer.End));
        long started = _time.GetTimestamp();

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.Gone);

        Ended().ShouldBe([5604, 700, 701], ignoreOrder: true);
        Elapsed(started).ShouldBeLessThan(TimeSpan.FromSeconds(22));
        Holder.ShouldBeNull();
        _log.Lines(DiagnosticEvents.StreamLeftoverEnded).ShouldBe(
            ["ended 'Battle.net': it did not close within 15 s", "ended 'editor': the person chose to end it", "ended 'protegido': the person chose to end it"],
            ignoreOrder: true);
    }

    [Fact]
    public async Task See_the_screen_ends_nobody_and_does_not_wait()
    {
        Covered();
        Open(5604, "Battle.net");
        Open(700, "editor");
        After(20, () => _leftovers.Answer(GameAnswer.Leave));
        long started = _time.GetTimestamp();

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.Kept);

        Ended().ShouldBeEmpty();
        Elapsed(started).ShouldBeLessThan(TimeSpan.FromSeconds(21));
    }

    [Fact]
    public async Task Without_an_answer_in_30_s_nobody_is_ended_and_the_name_stays_for_the_curtain()
    {
        Covered();
        Open(5604, "Battle.net");
        ProcessIdentity editor = Open(700, "editor");
        long started = _time.GetTimestamp();

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.NeedsPerson);

        Ended().ShouldBeEmpty();
        Elapsed(started).ShouldBe(TimeSpan.FromSeconds(45));
        Holder.ShouldBe(new LiveHolder(editor, "editor"));

        _leftovers.Answer(GameAnswer.End);
        Holder.ShouldBe(new LiveHolder(editor, "editor"), "too late: nobody listens any more");
    }

    // A window of Windows ("save changes?") takes the curtain away: the person is already looking at it.
    [Fact]
    public async Task A_curtain_that_leaves_takes_the_question_with_it()
    {
        Covered();
        Open(700, "editor");
        After(18, () => _live.ScreenChanged(LiveScreens.Curtain, shown: false));
        long started = _time.GetTimestamp();

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.NeedsPerson);

        Elapsed(started).ShouldBeLessThan(TimeSpan.FromSeconds(19));
        Holder!.Question.ShouldBeNull();
        Ended().ShouldBeEmpty();
    }

    // B answers and hides the curtain in the same moment.
    [Fact]
    public async Task An_answer_that_hides_the_curtain_still_counts()
    {
        Covered();
        Open(700, "editor");
        After(18, () =>
        {
            _leftovers.Answer(GameAnswer.Leave);
            _live.ScreenChanged(LiveScreens.Curtain, shown: false);
        });

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.Kept);
    }

    [Fact]
    public async Task A_program_that_closes_during_the_question_takes_it_away_and_the_store_goes_then()
    {
        Covered();
        Open(5604, "Battle.net");
        ProcessIdentity editor = Open(700, "editor");
        After(20, () => _env.Running.Remove(editor));
        LiveHolder? next = null;
        _env.Unkillable.Add(5604);
        After(21, () => next = Holder);

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.Held);

        Ended().ShouldBe([5604]);
        next.ShouldBe(new LiveHolder(_env.Running[0], "Battle.net", CurtainLauncher.BattleNet));
    }

    // The curtain would say "still open" about one that is gone, and "See the screen" would bring nobody.
    [Theory]
    [InlineData(700, "delta")]
    [InlineData(703, "editor")]
    public async Task One_that_closes_leaves_the_question_which_goes_on_about_the_other(int closes, string stays)
    {
        Covered();
        Open(700, "editor");
        Open(703, "delta");
        List<LiveHolder?> shown = [];
        After(16, () => shown.Add(Holder));
        After(20, () => _env.Running.RemoveAll(process => process.Id == closes));
        After(21, () => shown.Add(Holder));

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.NeedsPerson);

        shown.Select(holder => (holder!.Name, holder.Others)).ShouldBe([("editor", 1), (stays, 0)]);
        shown[1]!.Question.ShouldBe(shown[0]!.Question, "the time to answer is the same");
        _holders.ShouldBe(["editor", stays], "the curtain is told to draw the name again");
        Holder.ShouldBe(shown[1]! with { Question = null });
    }

    // It may still be saving: what was asked about is only ended by the answer.
    [Fact]
    public async Task One_that_hides_its_window_during_the_question_is_still_in_it()
    {
        Covered();
        ProcessIdentity editor = Open(700, "editor");
        After(20, () => _env.WithoutWindow.Add(editor.Id));
        LiveHolder? shown = null;
        After(21, () => shown = Holder);

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.NeedsPerson);

        shown!.Question.ShouldNotBeNull();
        Ended().ShouldBeEmpty();
    }

    [Fact]
    public async Task A_question_about_nobody_that_is_left_goes_even_with_another_program_open()
    {
        Covered();
        ProcessIdentity editor = Open(700, "editor");
        After(20, () =>
        {
            _env.Running.Remove(editor);
            Open(710, "relatorio");
        });
        long started = _time.GetTimestamp();

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.Held);

        (Holder!.Name, Holder.Question).ShouldBe(("relatorio", null));
        Elapsed(started).ShouldBeLessThan(TimeSpan.FromSeconds(21));
        Ended().ShouldBeEmpty();
    }

    // Until the next look at the list, the curtain would ask again what was just answered.
    [Theory]
    [InlineData(GameAnswer.End)]
    [InlineData(GameAnswer.Leave)]
    public async Task The_answer_takes_the_question_away_at_once(GameAnswer answer)
    {
        Covered();
        ProcessIdentity editor = Open(700, "editor");
        LiveHolder? after = null;
        After(18, () =>
        {
            _leftovers.Answer(answer);
            after = Holder;
        });

        await CloseAsync();

        after.ShouldBe(new LiveHolder(editor, "editor"));
    }

    [Fact]
    public async Task What_shows_up_after_the_answer_is_not_ended_and_nobody_is_asked_twice()
    {
        Covered();
        Open(700, "editor");
        ProcessIdentity? report = null;
        bool askedAgain = false;
        After(20, () =>
        {
            report = Open(710, "relatorio");
            _leftovers.Answer(GameAnswer.End);
        });
        _onDelay += elapsed => askedAgain |= elapsed > TimeSpan.FromSeconds(20.5) && Holder?.Question is not null;
        long started = _time.GetTimestamp();

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.Held);

        Ended().ShouldBe([700]);
        _env.Running.ShouldBe([report!]);
        askedAgain.ShouldBeFalse();
        Holder!.Name.ShouldBe("relatorio");
        Elapsed(started).ShouldBeLessThan(TimeSpan.FromSeconds(27));
    }

    [Fact]
    public async Task The_question_counts_each_program_once_by_its_name()
    {
        Covered();
        Open(700, "editor");
        Open(702, "Editor");
        Open(5604, "Battle.net");
        Open(703, "delta-shipping");
        LiveHolder? shown = null;
        After(16, () => shown = Holder);

        await CloseAsync();

        (shown!.Name, shown.Others).ShouldBe(("editor", 1));
    }

    [Fact]
    public async Task Without_the_curtain_of_the_ending_nobody_is_asked()
    {
        _live.StreamStarting("Tablet", "Sofá", curtain: false);
        _live.EndingReached(EndSessionStage.ClosingPlaynite);
        Open(700, "editor");
        long started = _time.GetTimestamp();

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.NeedsPerson);

        Elapsed(started).ShouldBe(TimeSpan.FromSeconds(15));
    }

    // CE3b: the name on the curtain.
    [Fact]
    public async Task The_curtain_reads_who_is_closing_and_the_next_one_only_when_that_goes()
    {
        Covered();
        ProcessIdentity agent = Open(27856, "Agent", window: false);
        ProcessIdentity store = Open(5604, "Battle.net");
        Open(703, "delta-shipping");
        After(3, () => _env.Running.Remove(store));
        After(5, () => _env.Running.RemoveAll(process => process.Id == 703));
        After(7, () => _env.Running.Remove(agent));

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.Gone);

        _holders.ShouldBe(["Battle.net", "Delta", "Agent"]);
        Holder.ShouldBeNull();
    }

    // What Playnite itself leaves behind goes in less than a second.
    [Fact]
    public async Task What_goes_by_itself_at_once_is_not_shown()
    {
        Covered();
        ProcessIdentity helper = Open(27856, "Agent", window: false);
        After(0.5, () => _env.Running.Remove(helper));

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.Gone);

        _holders.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_list_that_cannot_be_read_for_a_moment_does_not_end_the_wait()
    {
        ProcessIdentity store = Open(5604, "Battle.net");
        After(8, () => _group.Answers = false);
        After(10, () => _group.Answers = true);
        After(12, () => _env.Running.Remove(store));

        (await CloseAsync()).ShouldBe(StreamLeftoversResult.Gone);
    }

    // The gate lists who is left: it must still be there when the person answers.
    [Fact]
    public void The_gate_waits_longer_than_the_question() =>
        (StreamLeftoverRule.ClosesWithin + StreamLeftoverRule.AnswerWithin + StreamLeftovers.EndTimeout + StreamLeftovers.AnswerTimeout)
            .ShouldBeLessThan(LaunchWaitService.LeaveLastTimeout);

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

    [Fact]
    public async Task End_session_shows_the_new_stage_only_when_something_is_left()
    {
        LeaveWhenEmpty();
        _playnite.Gate = true;
        await EndSessionAsync();
        _stages.ShouldBe([EndSessionStage.ClosingPlaynite, EndSessionStage.EndingStream]);

        _stages.Clear();
        Open(5604, "Battle.net", closes: true);
        _playnite.Gate = true;
        await EndSessionAsync();
        _stages.ShouldBe([EndSessionStage.ClosingPlaynite, EndSessionStage.ClosingLeftovers, EndSessionStage.EndingStream]);
    }

    [Theory]
    [InlineData(GameAnswer.Leave, EndSessionResult.StreamKept, 1, "the gate was told; what was left: Kept")]
    [InlineData(GameAnswer.End, EndSessionResult.Ended, 0, "nobody holds the stream and the gate left")]
    public async Task The_answer_reaches_the_ending_and_the_gate_is_only_told_after_it(GameAnswer answer, EndSessionResult result, int released, string line)
    {
        Covered();
        Open(700, "editor");
        After(20, () =>
        {
            _playnite.Released.ShouldBe(0);
            _ending!.AnswerAboutLeftovers(answer);
        });

        (await EndSessionAsync()).Result.ShouldBe(result);

        _playnite.Released.ShouldBe(released);
        _stages.Contains(EndSessionStage.EndingStream).ShouldBe(answer == GameAnswer.End);
        _log.Coded[^1].ShouldBe((DiagnosticEvents.EndSessionDone, DiagnosticLevel.Info, "Playnite closed in 0 ms; " + line));
    }

    private EndSessionService? _ending;

    private Task<EndSessionOutcome> EndSessionAsync()
    {
        var store = new FakeSessionSnapshotStore
        {
            Content = SessionSnapshotSerializer.Serialize(
                SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _start, [], "tv-4k", "Sala").WithState(SessionState.Applied)),
        };
        _ending = new EndSessionService(
            new QuitFakes().NewCloser(_env, _settings),
            _playnite,
            new FakeSignal(),
            new SessionStatusReader(store),
            _time,
            (_, _) => Task.CompletedTask,
            _log,
            _leftovers);
        _ending.StageChanged += _stages.Add;
        return _ending.EndAsync(TestContext.Current.CancellationToken);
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

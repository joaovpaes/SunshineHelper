using Shouldly;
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

/// <summary>CE3c: the person left by Playnite's own menu, and the gate says that something opened in the stream is still there. The same
/// as after "End session", except with a game open: then nothing is closed (item 7 of addendum CE3 of ADR 0068).</summary>
public sealed class LeftByPlayniteTests
{
    private static readonly DateTimeOffset _start = new(2026, 12, 25, 11, 0, 0, TimeSpan.Zero);

    private readonly FakeGameEnvironment _env = new();
    private readonly QuitFakes _fakes = new();
    private readonly FakePlaynite _playnite = new();
    private readonly FakeTimeProvider _time = new(_start.AddMinutes(2));
    private readonly ListDiagnosticLog _log = new();
    private readonly LiveSessionOwner _live = new(new ListDiagnosticLog());
    private readonly FakeSessionSnapshotStore _store = new();
    private readonly FakeCurrentSettingsProvider _settings;
    private readonly EndSessionService _service;
    private readonly List<string> _told = [];
    private Action? _onDelay;

    public LeftByPlayniteTests()
    {
        _settings = new FakeCurrentSettingsProvider(AppSettings.CreateDefault() with { Features = new FeatureSettings().With(FeatureCatalog.EndLeftoversKey, true) });
        _playnite.NotRunning();
        _store.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _start, [], "tv-4k", "Sala").WithState(SessionState.Applied));
        _live.StreamStarting("Tablet", "Sofá", curtain: true);

        _service = ServiceWith(_playnite);
        _service.StageChanged += stage =>
        {
            // The curtain does this.
            _live.EndingReached(stage);
            _told.Add(stage.ToString());
        };
        _service.Finished += result => _told.Add("end:" + result);
    }

    private Task DelayAsync(TimeSpan wait, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        _time.Now += wait;
        _onDelay?.Invoke();

        // The gate leaves by itself once nobody else is in the group.
        _playnite.Gate = _env.Running.Count > 0;
        return Task.CompletedTask;
    }

    private ProcessIdentity Open(int id, string name, bool closes = false)
    {
        ProcessIdentity process = _env.Start(id, name, _start);
        if (closes)
        {
            _env.ClosesPolitely.Add(id);
        }

        return process;
    }

    private Task FollowAsync() => _service.FollowPlayniteAsync(TestContext.Current.CancellationToken);

    private void NothingHappened(int released)
    {
        _env.Calls.ShouldBeEmpty();
        _told.ShouldBeEmpty("the curtain of a person who left stays as it is");
        _playnite.Released.ShouldBe(released);
    }

    // The defect of 2026-12-23, by the other way out.
    [Fact]
    public async Task A_store_that_stayed_is_asked_to_close_and_the_stream_ends()
    {
        Open(5604, "Battle.net", closes: true);

        await FollowAsync();

        _env.Calls.ShouldBe(["closeWindow:5604:56040"]);
        _told.ShouldBe(["ClosingPlaynite", "ClosingLeftovers", "EndingStream", "end:Ended"]);
        _playnite.Asked.ShouldBe(0);
        _playnite.Released.ShouldBe(0);
        _log.Coded[^1].ShouldBe((DiagnosticEvents.EndSessionDone, DiagnosticLevel.Info, "the person left by Playnite; nobody holds the stream and the gate left"));
    }

    [Fact]
    public async Task The_person_is_asked_on_the_curtain_and_may_keep_it()
    {
        Open(700, "editor");
        _live.ScreenChanged(LiveScreens.Curtain, shown: true);
        _onDelay = () =>
        {
            if (_live.Current.Ending?.HeldBy?.Question is not null)
            {
                _service.AnswerAboutLeftovers(GameAnswer.Leave);
            }
        };

        await FollowAsync();

        _told.ShouldBe(["ClosingPlaynite", "ClosingLeftovers", "end:StreamKept"]);
        _playnite.Released.ShouldBe(1);
        _log.Coded[^1].Message.ShouldBe("the person left by Playnite; the gate was told; what was left: Kept");
    }

    [Fact]
    public async Task With_the_switch_off_the_gate_goes_at_once_and_nothing_is_written()
    {
        _settings.Current = _settings.Current with { Features = new FeatureSettings().With(FeatureCatalog.EndLeftoversKey, false) };
        Open(5604, "Battle.net");

        await FollowAsync();

        NothingHappened(released: 1);
        _log.Coded.ShouldBeEmpty();
    }

    // Playnite still says a game runs, also one that has no window yet.
    [Fact]
    public async Task With_a_game_that_Playnite_says_is_open_nothing_is_closed()
    {
        Open(900, "delta-launcher");
        _live.GameStarting("Delta", "Battle.net", string.Empty, string.Empty);

        await FollowAsync();

        NothingHappened(released: 1);
        _log.Coded.ShouldBe([(DiagnosticEvents.StreamHeld, DiagnosticLevel.Info, "the person left by Playnite, and nothing was closed: a game is open")]);
    }

    // D-CORTINA-FECHAR-SOZINHA: Playnite says "stopped" of a game of the Xbox store that goes on.
    [Fact]
    public async Task With_a_game_the_app_still_sees_nothing_is_closed()
    {
        ProcessIdentity game = Open(900, "delta-shipping");
        _live.GameStopped(_time.Now);
        _live.GameOnScreen(game, 9000);

        await FollowAsync();

        NothingHappened(released: 1);
    }

    // The app was opened in the middle of the stream: only the file of Playnite tells. Protected or older, it is a game all the same.
    [Theory]
    [InlineData("delta-shipping", 1)]
    [InlineData("delta-shipping", -30)]
    [InlineData("explorer", 1)]
    public async Task With_a_game_that_Playnites_file_leads_to_nothing_is_closed(string name, int startedAfterMinutes)
    {
        ProcessIdentity game = _env.Start(900, name, _start.AddMinutes(startedAfterMinutes));
        _fakes.Record(@"D:\Games\Delta", processId: 900);
        _fakes.Lookup.Running[900] = name;
        _fakes.Search.ById[900] = new FoundProcess(game, 9000, Elevated: false);

        await FollowAsync();

        NothingHappened(released: 1);
    }

    [Fact]
    public async Task A_Playnite_that_is_open_again_is_left_alone()
    {
        Open(5604, "Battle.net");
        var again = new FakePlaynite();

        await ServiceWith(again).FollowPlayniteAsync(TestContext.Current.CancellationToken);

        _env.Calls.ShouldBeEmpty();
        again.Released.ShouldBe(1);
        _log.Coded.ShouldBe([(DiagnosticEvents.StreamHeld, DiagnosticLevel.Info, "the person left by Playnite, and nothing was closed: Playnite is open again")]);
    }

    [Fact]
    public async Task Without_a_stream_nothing_is_closed()
    {
        _store.Content = null;
        Open(5604, "Battle.net");

        await FollowAsync();

        NothingHappened(released: 1);
        _log.Coded[^1].Message.ShouldEndWith("nothing was closed: there is no stream");
    }

    // Any program of the person can give that notice.
    [Fact]
    public async Task A_notice_without_a_gate_changes_nothing()
    {
        _playnite.Gate = false;
        Open(5604, "Battle.net");

        await FollowAsync();

        NothingHappened(released: 0);
        _log.Coded.ShouldBeEmpty();
    }

    [Fact]
    public async Task While_it_closes_what_was_left_End_session_waits_its_turn_and_the_other_way_round()
    {
        Open(5604, "Battle.net");
        Task<EndSessionOutcome>? second = null;
        Task? again = null;
        _onDelay = () =>
        {
            // Once: a request that got in would call this again.
            _onDelay = null;
            second = _service.EndAsync(CancellationToken.None);
            again = _service.FollowPlayniteAsync(CancellationToken.None);
        };

        await FollowAsync();

        (await second!).Result.ShouldBe(EndSessionResult.Busy);
        again!.IsCompletedSuccessfully.ShouldBeTrue();
        _told.ShouldBe(["ClosingPlaynite", "ClosingLeftovers", "EndingStream", "end:Ended"]);
        _playnite.Released.ShouldBe(0, "the gate is still needed");
        (await _service.EndAsync(TestContext.Current.CancellationToken)).Result.ShouldBe(EndSessionResult.NoGate, "the turn is over");
    }

    // The app is closing: the curtain must not wait for a stream it no longer ends.
    [Fact]
    public async Task One_that_is_cut_short_says_it_finished()
    {
        Open(5604, "Battle.net");
        using var stop = new CancellationTokenSource();
        _onDelay = stop.Cancel;

        await Should.ThrowAsync<OperationCanceledException>(() => _service.FollowPlayniteAsync(stop.Token));

        _told[^1].ShouldBe("end:PlayniteStillOpen");
    }

    private EndSessionService ServiceWith(FakePlaynite playnite) => new(
        _fakes.NewCloser(_env, _settings),
        playnite,
        new FakeSignal(),
        new SessionStatusReader(_store),
        _time,
        DelayAsync,
        _log,
        new StreamLeftovers(new FakeGroup(_env), playnite, _env, _settings, _live, name => name, _time, DelayAsync, _log));

    private sealed class FakeGroup(FakeGameEnvironment env) : IStreamGroup
    {
        public bool Ask() => true;

        public IReadOnlyList<StreamGroupMember>? Read() => [.. env.Running.Select(process => new StreamGroupMember(process, process.Id * 10, Elevated: false))];
    }
}

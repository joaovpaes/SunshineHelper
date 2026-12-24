using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>The person left the game by its own menu and it got stuck without a window (CE1c, D-PLAYNITE-PRESO-EM-EXECUCAO):
/// nobody asked the app to close anything, so it only ends the game when they say so.</summary>
public sealed class LeftByItsMenuTests : StuckGameTest
{
    private readonly CloseGameService _service;
    private readonly List<string> _said = [];

    public LeftByItsMenuTests()
    {
        _service = new CloseGameService(_env, _env, _settings, new SessionStatusReader(_store), _live, _time, _log, _env, _leaving);
        _service.Closing += process => _said.Add("closing:" + process);
        _service.Closed += result => _said.Add("closed:" + result);
        _service.StuckSettled += (process, result) => _said.Add("card:" + result);
        _live.ScreenChanged(LiveScreens.Curtain, shown: true);
    }

    private LiveGameQuestion? Question => _live.Current.Game.CloseRequest?.Question;

    private Task SettledAsync() => _service.Settling.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

    /// <summary>The window goes, and the curtain tells whoever closes games.</summary>
    private async Task LeaveAsync(double wait = 0)
    {
        WindowGoes();
        await _service.FollowLeftAsync(_game, TestContext.Current.CancellationToken);
        _waits.Advance(wait);
    }

    private void NothingHappens()
    {
        _waits.Advance(600);
        Question.ShouldBeNull();
        Kills.ShouldBe(0);
        _said.ShouldBeEmpty();
    }

    [Fact]
    public async Task Stuck_for_45_seconds_the_person_is_asked_and_has_30_to_answer()
    {
        DateTimeOffset gone = _time.Now;
        await LeaveAsync(44);
        Question.ShouldBeNull();

        _waits.Advance(2);

        Question.ShouldBe(new LiveGameQuestion(GameQuestion.Stuck, gone.AddSeconds(75)));
        GameRuns.ShouldBeTrue();
        _env.Calls.ShouldNotContain(call => call.StartsWith("closeWindow", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Ending_it_brings_Playnite_back_and_says_so()
    {
        await LeaveAsync(46);
        _env.Calls.Clear();

        _leaving.Answer(_game, GameAnswer.End);

        await SettledAsync();
        GameRuns.ShouldBeFalse();
        Kills.ShouldBe(1);
        _said.ShouldBe(["closed:Forced", "card:Forced"]);
        _env.Calls.ShouldContain("front:Playnite.FullscreenApp");
        Question.ShouldBeNull();
        _log.Entries.ShouldContain(entry => entry.Message.Contains("chose to end it", StringComparison.Ordinal));
        _log.Entries.ShouldNotContain(entry => entry.Message.Contains("was asked to close", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Leaving_it_open_changes_nothing_and_is_not_asked_again()
    {
        await LeaveAsync(46);

        _leaving.Answer(_game, GameAnswer.Leave);

        await SettledAsync();
        NothingHappens();
        GameRuns.ShouldBeTrue();
    }

    // It may be saving: without an answer the app never ends a game nobody asked it to close.
    [Fact]
    public async Task Without_an_answer_it_is_left_alone()
    {
        await LeaveAsync(74);
        Question.ShouldNotBeNull();

        _waits.Advance(2);

        await SettledAsync();
        NothingHappens();
        GameRuns.ShouldBeTrue();
    }

    [Fact]
    public async Task A_game_that_leaves_in_time_is_never_asked_about()
    {
        await LeaveAsync(30);

        _env.Running.Remove(_game);
        _waits.Advance(0);

        await SettledAsync();
        NothingHappens();
    }

    // A game that opens another window goes on: from then on it is as if nothing had happened.
    [Theory]
    [InlineData(10)]
    [InlineData(50)]
    public async Task A_window_that_comes_back_ends_the_wait(double after)
    {
        await LeaveAsync(after);

        WindowComesBack();
        _waits.Advance(2);

        await SettledAsync();
        NothingHappens();
    }

    [Fact]
    public async Task A_window_that_comes_back_as_the_person_answers_saves_the_game()
    {
        await LeaveAsync(46);
        WindowComesBack();

        _leaving.Answer(_game, GameAnswer.End);

        await SettledAsync();
        GameRuns.ShouldBeTrue();
        _said.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_program_that_only_started_the_game_is_not_asked_about()
    {
        InFolder(_env.Start(901, "delta-engine", _streamStart.AddMinutes(2)));

        await LeaveAsync(46);

        await SettledAsync();
        NothingHappens();
        GameRuns.ShouldBeTrue();
    }

    [Fact]
    public async Task Asked_to_close_meanwhile_it_is_ended_without_a_question()
    {
        var resolver = new PauseTargetResolver(new GameNameResolver(_fakes.Source, _fakes.Lookup), _fakes.Search);
        await LeaveAsync(20);

        Task<CloseGameOutcome> round = _service.HandleOverlayAsync(resolver, TestContext.Current.CancellationToken);
        _waits.Advance(5);
        (await Over(round)).Result.ShouldBe(CloseGameResult.AwaitingConfirmation);
        _said.Clear();
        _waits.Advance(19);
        GameRuns.ShouldBeTrue();
        _waits.Advance(2);

        await SettledAsync();
        GameRuns.ShouldBeFalse("45 s without a window, from when it went");
        _said.ShouldBe(["closed:Forced", "card:Forced"]);
    }

    [Fact]
    public async Task One_already_asked_to_close_keeps_the_wait_it_has()
    {
        _live.CloseRequested(_game, _time.Now);

        await LeaveAsync(60);

        Question.ShouldBeNull();
        GameRuns.ShouldBeTrue();
    }

    [Fact]
    public async Task Without_the_curtain_nobody_is_asked()
    {
        _live.ScreenChanged(LiveScreens.Curtain, shown: false);

        await LeaveAsync(46);

        NothingHappens();
        GameRuns.ShouldBeTrue();
    }

    [Fact]
    public async Task With_the_switch_off_nobody_follows_it()
    {
        _settings.Current = Settings(on: false);

        await LeaveAsync();

        _live.Current.Game.CloseRequest.ShouldBeNull();
        NothingHappens();
    }

    // The scheduled task only ends a program with a window: there would be nothing to offer.
    [Fact]
    public async Task One_that_runs_as_administrator_is_not_followed()
    {
        WindowGoes();
        InFolder(_game, window: false, elevated: true);

        await _service.FollowLeftAsync(_game, TestContext.Current.CancellationToken);

        _live.Current.Game.CloseRequest.ShouldBeNull();
        NothingHappens();
    }

    [Fact]
    public async Task A_protected_program_is_not_followed()
    {
        _settings.Current = Settings(protectedNames: [_game.Name]);

        await LeaveAsync();

        _live.Current.Game.CloseRequest.ShouldBeNull();
        NothingHappens();
    }

    [Fact]
    public async Task One_open_since_before_the_stream_is_not_followed()
    {
        ProcessIdentity before = _env.Start(902, "delta-shipping", _streamStart.AddMinutes(-5));
        _env.WithoutWindow.Add(before.Id);

        await _service.FollowLeftAsync(before, TestContext.Current.CancellationToken);

        _live.Current.Game.CloseRequest.ShouldBeNull();
        NothingHappens();
    }

    [Fact]
    public async Task Without_a_stream_it_is_not_followed()
    {
        _store.Content = null;

        await LeaveAsync();

        _live.Current.Game.CloseRequest.ShouldBeNull();
        NothingHappens();
    }

    // The app could not put the PC back after a stream: that session is over, and nobody is watching.
    [Fact]
    public async Task With_a_session_left_from_a_stream_that_ended_it_is_not_followed()
    {
        _store.Content = SessionSnapshotSerializer.Serialize(
            SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _streamStart, [], "tv-4k", "Sala").WithState(SessionState.RevertFailed));

        await LeaveAsync();

        _live.Current.Game.CloseRequest.ShouldBeNull();
        NothingHappens();
    }
}

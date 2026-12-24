using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>A game that was asked to close and keeps its window (CE1b): with the curtain on screen the person says whether to end
/// it. The curtain itself is in <c>CurtainGameQuestionTests</c>.</summary>
public sealed class AskAboutGameTests : StuckGameTest
{
    private readonly CloseGameService _service;
    private readonly List<string> _said = [];

    public AskAboutGameTests()
    {
        _service = new CloseGameService(_env, _env, _settings, new SessionStatusReader(_store), _live, _time, _log, _env, _leaving);
        _service.Closing += process => _said.Add("closing:" + process);
        _service.Closed += result => _said.Add("closed:" + result);
        _service.StuckSettled += (process, result) => _said.Add("card:" + result);
        _live.ScreenChanged(LiveScreens.Curtain, shown: true);
    }

    private bool Asking => _live.Current.Game.CloseRequest is { Question.About: GameQuestion.StillOpen };

    private Task<CloseGameOutcome> HoldAsync() => _service.HandleComboAsync(TestContext.Current.CancellationToken);

    private Task SettledAsync() => _service.Settling.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

    /// <summary>One hold that goes by without the game leaving, and the time until the question.</summary>
    private async Task<CloseGameOutcome> AskOnceAsync(double until = 16)
    {
        Task<CloseGameOutcome> round = HoldAsync();
        _waits.Advance(5);
        CloseGameOutcome outcome = await Over(round);
        outcome.Result.ShouldBe(CloseGameResult.AwaitingConfirmation);
        _said.Clear();
        _waits.Advance(until - 5);
        return outcome;
    }

    [Fact]
    public async Task The_question_comes_15_seconds_after_the_request_and_not_before()
    {
        await AskOnceAsync(until: 14);
        Asking.ShouldBeFalse();

        _waits.Advance(2);

        Asking.ShouldBeTrue();
        GameRuns.ShouldBeTrue();
    }

    [Fact]
    public async Task The_curtain_says_it_so_the_card_does_not() => (await AskOnceAsync()).OnCurtain.ShouldBeTrue();

    [Fact]
    public async Task Ending_it_ends_that_game_like_a_second_hold()
    {
        await AskOnceAsync();
        _env.Calls.Clear();

        _leaving.Answer(_game, GameAnswer.End);

        await SettledAsync();
        GameRuns.ShouldBeFalse();
        Kills.ShouldBe(1);
        _said.ShouldBe(["closing:" + _game.Name, "closed:Forced", "card:Forced"]);
        _env.Calls.ShouldContain("front:Playnite.FullscreenApp");
        _service.PendingConfirmation.ShouldBeNull();
        Asking.ShouldBeFalse();
    }

    [Fact]
    public async Task Seeing_it_leaves_it_open_and_the_next_hold_asks_politely_again()
    {
        await AskOnceAsync();
        _service.PendingConfirmation.ShouldBe(_game);

        _leaving.Answer(_game, GameAnswer.Leave);

        await SettledAsync();
        _service.PendingConfirmation.ShouldBeNull("the game may be asking whether to save");
        _waits.Advance(600);
        Kills.ShouldBe(0);
        _said.ShouldBeEmpty();
        Asking.ShouldBeFalse();
    }

    [Fact]
    public async Task Without_an_answer_it_is_left_open_45_seconds_after_the_request()
    {
        await AskOnceAsync(until: 44);
        Asking.ShouldBeTrue();

        _waits.Advance(2);

        await SettledAsync();
        Asking.ShouldBeFalse();
        Kills.ShouldBe(0);
        _leaving.Answer(_game, GameAnswer.End);
        _waits.Advance(60);
        GameRuns.ShouldBeTrue("too late to answer");
    }

    [Fact]
    public async Task A_window_that_goes_takes_the_question_away_and_the_45_seconds_count()
    {
        await AskOnceAsync();

        WindowGoes();
        _waits.Advance(2);
        Asking.ShouldBeFalse();
        _waits.Advance(44);
        GameRuns.ShouldBeTrue();
        _waits.Advance(2);

        await SettledAsync();
        _said.ShouldBe(["closed:Forced", "card:Forced"]);
    }

    [Fact]
    public async Task A_game_that_leaves_during_the_question_only_closed()
    {
        await AskOnceAsync();

        _env.Running.Remove(_game);
        _waits.Advance(0);

        await SettledAsync();
        Asking.ShouldBeFalse();
        Kills.ShouldBe(0);
    }

    // Nobody would see it: a profile without the curtain, or a window that took the curtain away.
    [Fact]
    public async Task Without_the_curtain_the_card_speaks_and_nobody_is_asked()
    {
        _live.ScreenChanged(LiveScreens.Curtain, shown: false);

        (await AskOnceAsync(until: 40)).OnCurtain.ShouldBeFalse();

        Asking.ShouldBeFalse();
    }

    [Fact]
    public async Task With_the_curtain_gone_the_question_goes_too()
    {
        await AskOnceAsync();

        _live.ScreenChanged(LiveScreens.Curtain, shown: false);
        _waits.Advance(2);

        Asking.ShouldBeFalse();
    }

    [Fact]
    public async Task With_the_switch_off_nobody_is_asked()
    {
        _settings.Current = Settings(on: false);

        (await AskOnceAsync(until: 40)).OnCurtain.ShouldBeFalse();

        Asking.ShouldBeFalse();
        Kills.ShouldBe(0);
    }

    [Fact]
    public async Task An_answer_about_another_game_changes_nothing()
    {
        await AskOnceAsync();

        _leaving.Answer(_game with { Id = 901 }, GameAnswer.End);
        _waits.Advance(4);

        Asking.ShouldBeTrue();
        GameRuns.ShouldBeTrue();
    }

    [Fact]
    public async Task A_second_hold_during_the_question_ends_the_game_once()
    {
        await AskOnceAsync();

        (await Over(HoldAsync())).Result.ShouldBe(CloseGameResult.Forced);
        _leaving.Answer(_game, GameAnswer.End);

        await SettledAsync();
        Kills.ShouldBe(1);
    }

    [Fact]
    public async Task A_round_longer_than_15_seconds_ends_before_the_question()
    {
        AppSettings settings = Settings();
        _settings.Current = settings with
        {
            Controller = settings.Controller with { CloseGame = settings.Controller.CloseGame with { PoliteTimeoutMs = 25_000 } },
        };
        Task<CloseGameOutcome> round = HoldAsync();

        _waits.Advance(24);
        Asking.ShouldBeFalse();
        _waits.Advance(2);

        (await Over(round)).Result.ShouldBe(CloseGameResult.AwaitingConfirmation);
        Asking.ShouldBeTrue();
    }

    // The round already tried to end it, and nobody waits for an answer any more.
    [Fact]
    public async Task With_ending_without_asking_on_there_is_nothing_to_ask()
    {
        _settings.Current = Settings(force: true);
        _env.Unkillable.Add(_game.Id);
        Task<CloseGameOutcome> round = HoldAsync();
        _waits.Advance(5);
        (await Over(round)).Result.ShouldBe(CloseGameResult.ForceFailed);

        _waits.Advance(15);

        Asking.ShouldBeFalse();
    }

    [Fact]
    public async Task A_game_Windows_does_not_end_is_told()
    {
        _env.Unkillable.Add(_game.Id);
        await AskOnceAsync();

        _leaving.Answer(_game, GameAnswer.End);

        await SettledAsync();
        _said.ShouldBe(["closing:" + _game.Name, "closed:ForceFailed", "card:ForceFailed"]);
    }

    [Fact]
    public async Task An_answer_after_the_stream_ended_ends_nothing()
    {
        await AskOnceAsync();
        _live.StreamEnded();

        _leaving.Answer(_game, GameAnswer.End);

        await SettledAsync();
        GameRuns.ShouldBeTrue();
        _said.ShouldBeEmpty();
    }

    // "Quit" in Moonlight: there is nobody in front of the screen.
    [Fact]
    public async Task Quit_in_Moonlight_never_asks()
    {
        var resolver = new PauseTargetResolver(new GameNameResolver(_fakes.Source, _fakes.Lookup), _fakes.Search);
        var closer = new QuitGameCloser(resolver, _env, _env, _env, _settings, _live, _time, _log, _leaving);
        Task<QuitCloseResult> closing = closer.CloseAsync(closer.Choose(_streamStart)!, TestContext.Current.CancellationToken);

        _waits.Advance(40);
        Asking.ShouldBeFalse();
        _waits.Advance(6);

        (await Over(closing)).ShouldBe(QuitCloseResult.StillOpen);
    }
}

using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>"Quit" in Moonlight and "End session" with a game that loses its window and does not leave (CE1).</summary>
public sealed class QuitStuckGameTests : StuckGameTest
{
    private readonly FakePlaynite _playnite = new();
    private readonly QuitGameCloser _closer;
    private readonly EndSessionService _endSession;

    public QuitStuckGameTests()
    {
        _closer = _fakes.NewCloser(_env, _settings, _live, _time, _leaving);
        _endSession = new EndSessionService(
            _closer,
            _playnite,
            new FakeSignal(),
            new SessionStatusReader(_store),
            _time,
            (_, _) => Task.CompletedTask,
            _log);
    }

    private Task<QuitCloseResult> QuitAsync() => _closer.CloseAsync(_closer.Choose(_streamStart)!, TestContext.Current.CancellationToken);

    private Task<EndSessionOutcome> EndAsync() => _endSession.EndAsync(TestContext.Current.CancellationToken);

    [Fact]
    public async Task Quit_ends_the_game_that_stayed_without_a_window()
    {
        HidesItsWindowWhenAsked();
        Task<QuitCloseResult> quit = QuitAsync();

        _waits.Advance(44);
        GameRuns.ShouldBeTrue();
        _waits.Advance(2);

        (await Over(quit)).ShouldBe(QuitCloseResult.Closed);
        GameRuns.ShouldBeFalse();
    }

    // Nobody is in front of the screen to answer "save before leaving?".
    [Fact]
    public async Task Quit_leaves_a_game_with_a_window_open()
    {
        Task<QuitCloseResult> quit = QuitAsync();

        _waits.Advance(46);

        (await Over(quit)).ShouldBe(QuitCloseResult.StillOpen);
        GameRuns.ShouldBeTrue();
        Kills.ShouldBe(0);
    }

    [Fact]
    public async Task Quit_takes_a_game_whose_window_was_already_gone()
    {
        WindowGoes();
        Task<QuitCloseResult> quit = QuitAsync();

        _waits.Advance(1);
        quit.IsCompleted.ShouldBeFalse("a game without a window is not a game that left");
        _env.Calls.ShouldNotContain(call => call.StartsWith("closeWindow", StringComparison.Ordinal));
        _waits.Advance(45);

        (await Over(quit)).ShouldBe(QuitCloseResult.Closed);
        GameRuns.ShouldBeFalse();
    }

    [Fact]
    public void With_the_switch_off_a_game_without_a_window_is_not_chosen()
    {
        _settings.Current = Settings(on: false);
        WindowGoes();

        _closer.Examine(_streamStart).Reason.ShouldBe(QuitChoiceReason.NoWindow);
    }

    [Fact]
    public async Task With_the_switch_off_quit_only_asks()
    {
        _settings.Current = Settings(on: false);
        HidesItsWindowWhenAsked();
        Task<QuitCloseResult> quit = QuitAsync();

        _waits.Advance(600);

        (await Over(quit)).ShouldBe(QuitCloseResult.StillOpen);
        GameRuns.ShouldBeTrue();
    }

    [Fact]
    public async Task Ending_the_session_ends_the_stuck_game_and_goes_on_to_Playnite()
    {
        HidesItsWindowWhenAsked();
        Task<EndSessionOutcome> end = EndAsync();

        _waits.Advance(44);
        _playnite.Asked.ShouldBe(0);
        _waits.Advance(2);

        (await Over(end)).Result.ShouldBe(EndSessionResult.Ended);
        GameRuns.ShouldBeFalse();
        _playnite.Asked.ShouldBe(1);
    }

    [Fact]
    public async Task Ending_the_session_stops_at_15_seconds_with_a_game_that_keeps_its_window()
    {
        Task<EndSessionOutcome> end = EndAsync();

        _waits.Advance(16);

        (await Over(end)).ShouldBe(new EndSessionOutcome(EndSessionResult.GameStillOpen, _game.Name));
        GameRuns.ShouldBeTrue();
        _playnite.Asked.ShouldBe(0);
    }

    [Fact]
    public void The_cards_and_the_curtain_wait_longer_than_the_slowest_end_of_the_session()
    {
        TimeSpan longest = EndSessionService.GameTimeout + LeavingGameRule.WithoutWindow + LeavingGameWait.Reading
            + EndSessionService.RecordTimeout + EndSessionService.PlayniteTimeout;

        CloseGameAlertModel.EndingFor.ShouldBeGreaterThan(longest);
        Domain.Transitions.CurtainTimings.Default.EndSession.ShouldBeGreaterThan(longest);
    }
}

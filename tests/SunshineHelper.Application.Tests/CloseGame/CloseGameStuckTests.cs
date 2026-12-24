using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>The combo and "Close the game" on the overlay with a game that loses its window and does not leave
/// (CE1, D-FECHAR-SEM-JANELA).</summary>
public sealed class CloseGameStuckTests : StuckGameTest
{
    private readonly CloseGameService _service;
    private readonly PauseTargetResolver _resolver;
    private readonly List<CloseGameResult> _curtain = [];
    private readonly List<(string Process, CloseGameResult Result)> _settled = [];

    public CloseGameStuckTests()
    {
        _resolver = new PauseTargetResolver(new GameNameResolver(_fakes.Source, _fakes.Lookup), _fakes.Search);
        _service = new CloseGameService(_env, _env, _settings, new SessionStatusReader(_store), _live, _time, _log, _env, _leaving);
        _service.Closed += _curtain.Add;
        _service.StuckSettled += (process, result) => _settled.Add((process, result));
    }

    private Task<CloseGameOutcome> HoldAsync() => _service.HandleComboAsync(TestContext.Current.CancellationToken);

    private Task<CloseGameOutcome> ChooseAsync() => _service.HandleOverlayAsync(_resolver, TestContext.Current.CancellationToken);

    /// <summary>The app after a round that waits for a second one.</summary>
    private Task<string?> WatchAsync() => _service.WatchLateExitAsync(TestContext.Current.CancellationToken);

    /// <summary>What is said after the round was said.</summary>
    private Task SettledAsync() => _service.Settling.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

    /// <summary>One hold that goes by without the game leaving.</summary>
    private async Task AskOnceAsync()
    {
        Task<CloseGameOutcome> round = HoldAsync();
        _waits.Advance(5);
        (await Over(round)).Result.ShouldBe(CloseGameResult.AwaitingConfirmation);
    }

    // The game of 2026-12-23: asked at 08:37:22, no window, and the program only ended almost three minutes later.
    [Fact]
    public async Task The_stuck_game_is_ended_45_seconds_after_the_request_and_Playnite_comes_back()
    {
        HidesItsWindowWhenAsked();
        await AskOnceAsync();
        Task<string?> watch = WatchAsync();
        _env.Calls.Clear();

        _waits.Advance(39);
        GameRuns.ShouldBeTrue();
        _waits.Advance(2);

        await SettledAsync();
        GameRuns.ShouldBeFalse();
        _settled.ShouldBe([(_game.Name, CloseGameResult.Forced)]);
        _curtain.ShouldBe([CloseGameResult.AwaitingConfirmation, CloseGameResult.Forced]);
        _env.Calls.ShouldContain("front:Playnite.FullscreenApp");
        (await Over(watch)).ShouldBeNull();
    }

    [Fact]
    public async Task With_the_switch_off_the_app_only_asks()
    {
        _settings.Current = Settings(on: false);
        HidesItsWindowWhenAsked();
        await AskOnceAsync();

        _waits.Advance(600);

        GameRuns.ShouldBeTrue();
        await SettledAsync();
        _settled.ShouldBeEmpty();
        _live.Current.Game.CloseRequest!.GoneAt.ShouldBeNull();
    }

    [Fact]
    public async Task With_the_switch_off_the_overlay_still_refuses_a_game_without_a_window()
    {
        _settings.Current = Settings(on: false);
        WindowGoes();

        (await Over(ChooseAsync())).Result.ShouldBe(CloseGameResult.NoTarget);
    }

    [Fact]
    public async Task A_game_that_still_has_a_window_is_never_ended_by_the_app()
    {
        await AskOnceAsync();

        _waits.Advance(600);

        GameRuns.ShouldBeTrue();
        await SettledAsync();
        _settled.ShouldBeEmpty();
        _curtain.ShouldBe([CloseGameResult.AwaitingConfirmation]);
    }

    [Fact]
    public async Task A_slow_game_that_leaves_on_its_own_says_closed_and_not_ended()
    {
        HidesItsWindowWhenAsked();
        await AskOnceAsync();
        Task<string?> watch = WatchAsync();
        _waits.Advance(8);

        _env.Running.Remove(_game);
        _waits.Advance(0);

        (await Over(watch)).ShouldBe(_game.Name);
        await SettledAsync();
        _settled.ShouldBeEmpty();
        _curtain.ShouldBe([CloseGameResult.AwaitingConfirmation, CloseGameResult.Closed]);
    }

    [Fact]
    public async Task A_second_hold_still_ends_it_at_once()
    {
        HidesItsWindowWhenAsked();
        await AskOnceAsync();

        (await Over(HoldAsync())).Result.ShouldBe(CloseGameResult.Forced);
        _waits.Advance(60);

        await SettledAsync();
        Kills.ShouldBe(1);
        _settled.ShouldBeEmpty();
    }

    // The second part of D-FECHAR-SEM-JANELA: the overlay answered that there was no window to ask.
    [Fact]
    public async Task Choosing_it_on_the_overlay_with_the_window_gone_counts_as_a_request()
    {
        WindowGoes();
        Task<CloseGameOutcome> round = ChooseAsync();
        _waits.Advance(5);
        (await Over(round)).Result.ShouldBe(CloseGameResult.AwaitingConfirmation);
        _env.Calls.ShouldNotContain(call => call.StartsWith("closeWindow", StringComparison.Ordinal));

        _waits.Advance(41);

        await SettledAsync();
        _settled.ShouldBe([(_game.Name, CloseGameResult.Forced)]);
    }

    [Fact]
    public async Task Asked_again_after_the_second_choice_ran_out_the_count_goes_on_and_the_round_says_ended()
    {
        HidesItsWindowWhenAsked();
        await AskOnceAsync();
        _waits.Advance(37);

        Task<CloseGameOutcome> again = ChooseAsync();
        _waits.Advance(4);

        (await Over(again)).Result.ShouldBe(CloseGameResult.Forced);
        await SettledAsync();
        Kills.ShouldBe(1);
        _settled.ShouldBeEmpty("the round itself says it");
    }

    [Fact]
    public async Task Ended_while_the_app_still_watches_for_a_late_exit_it_is_told_once()
    {
        HidesItsWindowWhenAsked();
        await AskOnceAsync();
        _waits.Advance(25);
        Task<CloseGameOutcome> again = ChooseAsync();
        _waits.Advance(5);
        (await Over(again)).Result.ShouldBe(CloseGameResult.AwaitingConfirmation);
        Task<string?> watch = WatchAsync();

        _waits.Advance(12);

        await SettledAsync();
        (await Over(watch)).ShouldBeNull();
        _settled.ShouldBe([(_game.Name, CloseGameResult.Forced)]);
        _curtain.ShouldBe([CloseGameResult.AwaitingConfirmation, CloseGameResult.AwaitingConfirmation, CloseGameResult.Forced]);
    }

    [Fact]
    public async Task The_end_of_the_stream_does_not_stop_the_count_and_nobody_is_told()
    {
        HidesItsWindowWhenAsked();
        await AskOnceAsync();
        _live.StreamEnded();
        _service.Reset();
        _env.Calls.Clear();

        _waits.Advance(41);

        await SettledAsync();
        GameRuns.ShouldBeFalse();
        _settled.ShouldBeEmpty();
        _env.Calls.ShouldNotContain(call => call.StartsWith("front:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task With_another_game_starting_the_card_tells_it_and_Playnite_stays_where_it_is()
    {
        HidesItsWindowWhenAsked();
        await AskOnceAsync();
        _live.GameStarting("Echo", "Steam", @"D:\Games\Echo", string.Empty);
        _env.Calls.Clear();

        _waits.Advance(41);

        await SettledAsync();
        GameRuns.ShouldBeFalse();
        _settled.ShouldBe([(_game.Name, CloseGameResult.Forced)]);
        _curtain.ShouldBe([CloseGameResult.AwaitingConfirmation]);
        _env.Calls.ShouldNotContain(call => call.StartsWith("front:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_game_Windows_does_not_end_is_told_too()
    {
        _env.Unkillable.Add(_game.Id);
        HidesItsWindowWhenAsked();
        await AskOnceAsync();

        _waits.Advance(41);

        await SettledAsync();
        _settled.ShouldBe([(_game.Name, CloseGameResult.ForceFailed)]);
        _curtain.ShouldBe([CloseGameResult.AwaitingConfirmation, CloseGameResult.ForceFailed]);
    }

    [Fact]
    public async Task Ending_without_asking_stays_the_choice_of_who_turned_it_on()
    {
        _settings.Current = Settings(force: true);
        Task<CloseGameOutcome> round = HoldAsync();

        _waits.Advance(5);

        (await Over(round)).Result.ShouldBe(CloseGameResult.Forced);
        _waits.Advance(60);
        await SettledAsync();
        Kills.ShouldBe(1);
        _settled.ShouldBeEmpty();
    }
}

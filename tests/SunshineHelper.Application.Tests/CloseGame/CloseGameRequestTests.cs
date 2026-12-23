using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>REF9b (ADR 0069): which game was asked to close, and when, is noted for the rest of the app. Only a request that
/// reached the game counts.</summary>
public sealed class CloseGameRequestTests : CloseGameServiceTest
{
    private LiveCloseRequest? Noted => _live.Current.Game.CloseRequest;

    [Fact]
    public async Task The_request_is_noted_while_the_game_has_not_answered_yet()
    {
        _env.WaitGate = new TaskCompletionSource();
        DateTimeOffset asked = _time.Now;

        Task<CloseGameOutcome> round = HoldAsync();

        Noted.ShouldBe(new LiveCloseRequest(_game, asked));
        Advance(TimeSpan.FromSeconds(5));
        _env.WaitGate.SetResult();
        (await round).Result.ShouldBe(CloseGameResult.AwaitingConfirmation);
        Noted.ShouldBe(new LiveCloseRequest(_game, asked));
    }

    [Fact]
    public async Task The_curtain_comes_up_before_the_request()
    {
        LiveCloseRequest? known = null;
        _service.Closing += _ => known = Noted;

        await HoldAsync();

        known.ShouldBeNull();
        Noted.ShouldNotBeNull();
    }

    [Fact]
    public async Task The_second_hold_ends_the_game_and_the_hour_is_still_that_of_the_request()
    {
        DateTimeOffset asked = _time.Now;
        await HoldAsync();
        Advance(TimeSpan.FromSeconds(10));

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.Forced);

        Noted.ShouldBe(new LiveCloseRequest(_game, asked));
    }

    [Fact]
    public async Task A_round_that_starts_over_is_a_new_request()
    {
        await HoldAsync();
        Advance(CloseGameService.ConfirmWindow);

        await HoldAsync();

        Noted.ShouldBe(new LiveCloseRequest(_game, _time.Now));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_game_of_administrator_is_asked_through_the_task(bool shortcut)
    {
        _env.AllowTask();
        _env.FocusElevated(_game);

        await RunAsync(shortcut);

        _env.Calls.ShouldContain("task:close:200");
        Noted.ShouldBe(new LiveCloseRequest(_game, _time.Now));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_game_of_administrator_that_could_not_be_asked_leaves_no_note(bool shortcut)
    {
        _env.FocusElevated(_game);

        await RunAsync(shortcut);

        Noted.ShouldBeNull();
    }

    [Fact]
    public async Task A_game_already_gone_was_not_asked()
    {
        _env.Running.Remove(_game);

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.Closed);

        Noted.ShouldBeNull();
    }

    private Task RunAsync(bool shortcut) =>
        shortcut ? _service.CloseElevatedWindowAsync(_env.Foreground, TestContext.Current.CancellationToken) : HoldAsync();
}

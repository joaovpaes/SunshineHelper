using Shouldly;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Domain.Tests.Session;

/// <summary>When a game that was asked to close is ended (addendum 14 of docs/adr/0016-fechar-jogo-pelo-controle.md, CE1).</summary>
public sealed class LeavingGameRuleTests
{
    private static readonly DateTimeOffset _asked = new(2026, 12, 23, 8, 37, 22, TimeSpan.Zero);

    /// <summary>Reads every 2 s from the request on, until something other than waiting comes out.</summary>
    /// <returns>What came out, and how many seconds after the request.</returns>
    private static (LeavingGameStep Step, double After) Run(
        Func<double, bool> hasWindow, Func<double, bool>? frozen = null, LeavingGame? before = null, double shownLimit = 45, double every = 2, double? askAfter = null, bool requested = true)
    {
        LeavingGame game = LeavingGameRule.Start(_asked, before);
        for (double at = 0; at < 600; at += every)
        {
            (game, LeavingGameStep step) = LeavingGameRule.Read(
                game, _asked.AddSeconds(at), hasWindow(at), frozen?.Invoke(at) ?? false, TimeSpan.FromSeconds(shownLimit),
                askAfter is { } after ? TimeSpan.FromSeconds(after) : null, requested);
            if (step != LeavingGameStep.Wait)
            {
                return (step, at);
            }
        }

        return (LeavingGameStep.Wait, 600);
    }

    private static LeavingGame GoneFor(double seconds, double readAgo) =>
        new(_asked.AddSeconds(-seconds), _asked.AddSeconds(-seconds), _asked.AddSeconds(-readAgo));

    [Fact]
    public void A_game_without_a_window_is_ended_45_seconds_after_it_went() =>
        Run(at => at < 4).ShouldBe((LeavingGameStep.End, 50)); // Seen gone at 4 s; 49 s is between two readings.

    [Fact]
    public void The_slowest_normal_exit_measured_is_left_alone() =>
        Run(_ => false).After.ShouldBeGreaterThan(35.3);

    [Fact]
    public void A_game_that_still_has_a_window_is_never_ended() =>
        Run(_ => true).ShouldBe((LeavingGameStep.StillOpen, 46));

    [Fact]
    public void Whoever_answers_the_save_question_late_gets_the_whole_time() =>
        Run(at => at < 40).ShouldBe((LeavingGameStep.End, 86));

    [Fact]
    public void A_window_that_comes_back_starts_the_count_again() =>
        Run(at => at is < 2 or (>= 30 and < 34)).ShouldBe((LeavingGameStep.End, 80));

    [Fact]
    public void A_window_that_comes_back_after_the_request_ran_out_ends_the_wait() =>
        Run(at => at is < 20 or >= 50).ShouldBe((LeavingGameStep.StillOpen, 50));

    [Fact]
    public void Asked_again_the_time_without_a_window_goes_on() =>
        Run(_ => false, before: GoneFor(30, readAgo: 2)).ShouldBe((LeavingGameStep.End, 16));

    // The game may have come back and gone again since: only what was followed counts.
    [Fact]
    public void Asked_again_much_later_the_count_starts_again() =>
        Run(_ => false, before: GoneFor(3600, readAgo: 11)).ShouldBe((LeavingGameStep.End, 46));

    [Fact]
    public void Asked_again_with_the_window_open_the_request_holds_the_whole_time() =>
        Run(_ => true, before: new LeavingGame(_asked.AddSeconds(-40), null, _asked)).ShouldBe((LeavingGameStep.StillOpen, 46));

    [Fact]
    public void Ending_the_session_gives_up_sooner_on_a_game_with_a_window() =>
        Run(_ => true, shownLimit: 15).ShouldBe((LeavingGameStep.StillOpen, 16));

    // CE1b: it may be asking whether to save, so only the person can say what to do.
    [Fact]
    public void A_game_that_still_has_a_window_15_seconds_later_is_asked_about() =>
        Run(_ => true, askAfter: 15).ShouldBe((LeavingGameStep.Ask, 16));

    [Fact]
    public void A_game_without_a_window_is_never_asked_about() =>
        Run(_ => false, askAfter: 15).ShouldBe((LeavingGameStep.End, 46));

    [Fact]
    public void A_window_that_comes_back_after_that_is_asked_about_at_once() =>
        Run(at => at is < 4 or >= 30, askAfter: 15).ShouldBe((LeavingGameStep.Ask, 30));

    [Fact]
    public void A_frozen_game_is_not_asked_about_until_it_runs_again() =>
        Run(_ => true, frozen: at => at is >= 10 and < 100, askAfter: 15).ShouldBe((LeavingGameStep.Ask, 106));

    // CE1c: the person left by the game's own menu, so nobody asked the app to close anything.
    [Fact]
    public void A_stuck_game_nobody_asked_to_close_is_asked_about_and_not_ended() =>
        Run(_ => false, shownLimit: 0, requested: false).ShouldBe((LeavingGameStep.Ask, 46));

    [Fact]
    public void Its_window_back_ends_the_wait_at_once() =>
        Run(at => at >= 10, shownLimit: 0, requested: false).ShouldBe((LeavingGameStep.StillOpen, 10));

    [Theory]
    [InlineData(74, LeavingGameStep.Ask)]
    [InlineData(75, LeavingGameStep.StillOpen)]
    public void Without_an_answer_in_30_seconds_the_stuck_game_is_left_alone(int seconds, LeavingGameStep expected)
    {
        var game = new LeavingGame(_asked, _asked, _asked.AddSeconds(73));

        LeavingGameRule.Read(game, _asked.AddSeconds(seconds), hasWindow: false, frozen: false, TimeSpan.Zero, requested: false).Step.ShouldBe(expected);
    }

    [Fact]
    public void The_question_ends_with_the_request()
    {
        var game = new LeavingGame(_asked, null, _asked.AddSeconds(44));

        LeavingGameRule.Read(game, _asked.AddSeconds(45), hasWindow: true, frozen: false, LeavingGameRule.RequestHolds, LeavingGameRule.AskAfter)
            .Step.ShouldBe(LeavingGameStep.StillOpen);
    }

    [Fact]
    public void A_frozen_game_cannot_leave_so_its_time_does_not_count() =>
        Run(_ => false, frozen: at => at is >= 10 and < 100).ShouldBe((LeavingGameStep.End, 136));

    [Fact]
    public void A_frozen_game_is_not_ended_even_when_its_time_is_up() =>
        Run(_ => false, frozen: _ => true, before: GoneFor(50, readAgo: 0)).Step.ShouldBe(LeavingGameStep.Wait);

    [Fact]
    public void The_time_the_pc_slept_does_not_count()
    {
        LeavingGame game = LeavingGameRule.Start(_asked);
        (game, _) = LeavingGameRule.Read(game, _asked, hasWindow: false, frozen: false, LeavingGameRule.RequestHolds);

        (game, LeavingGameStep step) = LeavingGameRule.Read(game, _asked.AddHours(8), hasWindow: false, frozen: false, LeavingGameRule.RequestHolds);

        step.ShouldBe(LeavingGameStep.Wait);
        game.GoneAt.ShouldBe(_asked.AddHours(8));
    }
}

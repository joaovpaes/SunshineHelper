using Shouldly;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Domain.Tests.Session;

/// <summary>REF9b (ADR 0069): how long the window of the game, the request to close it and the end of the session are
/// known.</summary>
public class LiveSessionLeavingTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 23, 20, 0, 0, TimeSpan.Zero);
    private static readonly ProcessIdentity _charlie = new(200, "Charlie", _now.AddMinutes(-5));

    private static readonly LiveGameQuestion _question = new(GameQuestion.StillOpen, _now.AddSeconds(45));

    private static LiveSession Starting(LiveSession known) => LiveSessionRule.GameStarting(known, "Delta", "Steam", @"C:\Games\Delta", "delta.png");

    private static LiveSession Playing() => Starting(LiveSessionRule.StreamStarting(LiveSession.Empty, "Tablet", "Sofá", curtain: true));

    private static LiveSession OnScreen() => LiveSessionRule.GameOnScreen(Playing(), _charlie, 2000);

    private static LiveSession Gone() => LiveSessionRule.GameWindowGone(OnScreen(), _now);

    private static LiveSession Asked() => LiveSessionRule.CloseRequested(Playing(), _charlie, _now);

    private static LiveSession Ending(EndSessionStage stage = EndSessionStage.ClosingGame) => LiveSessionRule.EndingReached(Playing(), stage);

    [Fact]
    public void A_game_that_is_only_starting_has_no_window_no_request_and_no_ending()
    {
        Playing().Game.Window.ShouldBeNull();
        Playing().Game.CloseRequest.ShouldBeNull();
        Playing().Ending.ShouldBeNull();
    }

    [Fact]
    public void The_game_in_front_adds_its_window_to_what_Playnite_told()
    {
        LiveSession before = Playing();

        OnScreen().ShouldBe(before with { Game = before.Game with { Window = new LiveGameWindow(_charlie, 2000, GoneAt: null) } });
    }

    [Fact]
    public void A_window_that_went_says_which_one_and_when()
    {
        LiveSession before = OnScreen();

        Gone().ShouldBe(before with { Game = before.Game with { Window = new LiveGameWindow(_charlie, 2000, _now) } });
    }

    [Fact]
    public void The_same_program_that_came_back_is_a_new_window()
    {
        var again = new ProcessIdentity(201, "Charlie", _now.AddSeconds(3));

        LiveSessionRule.GameOnScreen(Gone(), again, 2010).Game.Window.ShouldBe(new LiveGameWindow(again, 2010, GoneAt: null));
    }

    // Rule 6 of the ADR: "unknown" is not "gone".
    [Fact]
    public void A_window_nobody_watches_any_more_is_unknown_and_never_gone()
    {
        LiveSession unwatched = LiveSessionRule.GameUnwatched(OnScreen());

        unwatched.ShouldBe(Playing());
        LiveSessionRule.GameWindowGone(unwatched, _now).ShouldBe(Playing());
    }

    [Fact]
    public void A_window_that_went_stays_gone_since_the_first_time()
    {
        LiveSessionRule.GameUnwatched(Gone()).ShouldBe(Gone());
        LiveSessionRule.GameWindowGone(Gone(), _now.AddSeconds(5)).ShouldBe(Gone());
    }

    [Theory]
    [InlineData("stream starting")]
    [InlineData("stream ended")]
    [InlineData("game starting")]
    [InlineData("game closing")]
    [InlineData("Playnite left")]
    [InlineData("ending reached")]
    public void Nobody_waits_for_the_window_after(string what)
    {
        LiveSessionEvents.After(OnScreen(), what).Game.Window.ShouldBeNull();
        LiveSessionEvents.After(Gone(), what).Game.Window.ShouldBeNull();
    }

    [Theory]
    [InlineData("profile applied")]
    [InlineData("Playnite answered")]
    [InlineData("start cancelled")]
    [InlineData("game stopped")]
    [InlineData("game named")]
    [InlineData("close requested")]
    [InlineData("ending finished")]
    [InlineData("store in front")]
    [InlineData("curtain gone")]
    public void The_window_stays_as_it_was_after(string what)
    {
        LiveSessionEvents.After(OnScreen(), what).Game.Window.ShouldBe(OnScreen().Game.Window);
        LiveSessionEvents.After(Gone(), what).Game.Window.ShouldBe(Gone().Game.Window);
    }

    [Theory]
    [InlineData("Echo")]
    [InlineData(null)]
    public void Who_closes_the_game_gives_its_name(string? name)
    {
        LiveSession before = Playing();

        LiveSessionRule.GameClosing(OnScreen(), name).ShouldBe(before with { Game = before.Game with { Name = name } });
    }

    [Fact]
    public void Playnite_leaving_says_nothing_else()
    {
        LiveSessionRule.PlayniteLeft(Gone()).ShouldBe(Playing());
    }

    [Fact]
    public void A_request_to_close_says_to_which_program_and_when()
    {
        LiveSession before = OnScreen();

        LiveSessionRule.CloseRequested(before, _charlie, _now)
            .ShouldBe(before with { Game = before.Game with { CloseRequest = new LiveCloseRequest(_charlie, _now) } });
    }

    [Fact]
    public void Asking_again_counts_from_the_new_request()
    {
        var other = new ProcessIdentity(300, "Echo", _now);

        LiveSessionRule.CloseRequested(Asked(), other, _now.AddMinutes(1)).Game.CloseRequest.ShouldBe(new LiveCloseRequest(other, _now.AddMinutes(1)));
    }

    // CE1: what the curtain needs to know to stay until the game is ended.
    [Fact]
    public void Only_the_game_that_was_asked_says_since_when_it_has_no_window()
    {
        LiveSession asked = Asked();

        LiveSession leaving = LiveSessionRule.GameLeaving(asked, _charlie, _now.AddSeconds(4));

        leaving.ShouldBe(asked with { Game = asked.Game with { CloseRequest = new LiveCloseRequest(_charlie, _now, _now.AddSeconds(4)) } });
        LiveSessionRule.GameLeaving(leaving, _charlie, goneAt: null).ShouldBe(asked);
        LiveSessionRule.GameLeaving(asked, _charlie with { Id = 201 }, _now).ShouldBe(asked);
        LiveSessionRule.GameLeaving(Playing(), _charlie, _now).ShouldBe(Playing());
    }

    // CE1b: what the curtain needs to know to ask.
    [Fact]
    public void Only_the_game_that_was_asked_to_close_is_asked_about()
    {
        LiveSession asked = Asked();

        LiveSession asking = LiveSessionRule.GameAskedAbout(asked, _charlie, _question);

        asking.ShouldBe(asked with { Game = asked.Game with { CloseRequest = new LiveCloseRequest(_charlie, _now, Question: _question) } });
        LiveSessionRule.GameAskedAbout(asking, _charlie, question: null).ShouldBe(asked);
        LiveSessionRule.GameAskedAbout(asked, _charlie with { Id = 201 }, _question).ShouldBe(asked);
        LiveSessionRule.GameAskedAbout(Playing(), _charlie, _question).ShouldBe(Playing());
    }

    [Fact]
    public void A_new_request_asks_nothing_yet() =>
        LiveSessionRule.CloseRequested(LiveSessionRule.GameAskedAbout(Asked(), _charlie, _question), _charlie, _now).ShouldBe(Asked());

    // "Quit" in Moonlight asks the game on its own thread: the end of the stream can be heard before or after.
    [Fact]
    public void The_request_lasts_until_another_game_starts_or_the_game_is_back_on_screen()
    {
        LiveSessionEvents.Where(Asked(), known => known.Game.CloseRequest is null).ShouldBe(["game starting", "game on screen"]);
    }

    [Fact]
    public void A_start_with_no_stream_is_not_another_game_of_the_session()
    {
        LiveSession before = LiveSessionRule.StreamEnded(Asked());

        Starting(before).ShouldBe(before with { Game = before.Game with { FollowedByPlaynite = true } });
    }

    [Theory]
    [InlineData(EndSessionStage.ClosingGame, true)]
    [InlineData(EndSessionStage.ClosingPlaynite, false)]
    [InlineData(EndSessionStage.EndingStream, false)]
    public void The_first_stage_says_whether_there_was_a_game_to_close(EndSessionStage first, bool withGame)
    {
        Ending(first).ShouldBe(Playing() with { Ending = new LiveEnding(first, withGame) });
    }

    [Theory]
    [InlineData(EndSessionStage.ClosingGame, true)]
    [InlineData(EndSessionStage.ClosingPlaynite, false)]
    public void The_next_stages_only_say_how_far_it_is(EndSessionStage first, bool withGame)
    {
        LiveSession before = LiveSessionRule.GameOnScreen(Ending(first), _charlie, 2000);

        LiveSessionRule.EndingReached(before, EndSessionStage.EndingStream)
            .ShouldBe(before with { Ending = new LiveEnding(EndSessionStage.EndingStream, withGame) });
    }

    [Fact]
    public void Ending_the_session_lasts_until_it_stops_or_another_stream_starts()
    {
        LiveSessionEvents.Where(Ending(), known => known.Ending is null).ShouldBe(["stream starting", "ending stopped"]);
        LiveSessionRule.EndingFinished(Ending(), ended: false).ShouldBe(Playing());
    }

    // CE3b: Playnite is closed, but only the end of the stream is the end.
    [Fact]
    public void Once_everything_is_closed_the_ending_lasts_until_the_stream_ends()
    {
        LiveSession closed = LiveSessionRule.EndingFinished(Ending(EndSessionStage.EndingStream), ended: true);

        closed.ShouldBe(Ending(EndSessionStage.EndingStream));
        LiveSessionRule.StreamEnded(closed).Ending.ShouldBeNull();
    }

    [Fact]
    public void A_stream_that_ended_first_leaves_the_ending_to_whoever_runs_it()
    {
        LiveSession over = LiveSessionRule.StreamEnded(Ending(EndSessionStage.ClosingPlaynite));

        over.Ending.ShouldBe(new LiveEnding(EndSessionStage.ClosingPlaynite, WithGame: false));
        LiveSessionRule.EndingFinished(over, ended: true).Ending.ShouldBeNull();
    }

    [Fact]
    public void An_ending_after_one_that_stopped_is_a_new_one()
    {
        LiveSession finished = LiveSessionRule.EndingFinished(Ending(EndSessionStage.ClosingGame), ended: false);

        LiveSessionRule.EndingReached(finished, EndSessionStage.ClosingPlaynite).Ending
            .ShouldBe(new LiveEnding(EndSessionStage.ClosingPlaynite, WithGame: false));
    }

    [Fact]
    public void A_stage_that_goes_back_is_another_ending() =>
        LiveSessionRule.EndingReached(Held() with { Ending = Held().Ending! with { WithGame = true } }, EndSessionStage.ClosingPlaynite).Ending
            .ShouldBe(new LiveEnding(EndSessionStage.ClosingPlaynite, WithGame: false));

    // CE3b: the program that keeps the stream open.
    private static readonly LiveHolder _holder = new(_charlie, "Charlie", Store: null, Others: 1, _question with { About = GameQuestion.HoldsStream });

    private static LiveSession Held() =>
        LiveSessionRule.EndingHeldBy(LiveSessionRule.EndingReached(Ending(EndSessionStage.ClosingPlaynite), EndSessionStage.ClosingLeftovers), _holder);

    [Fact]
    public void What_keeps_the_stream_open_is_part_of_the_ending()
    {
        Held().Ending.ShouldBe(new LiveEnding(EndSessionStage.ClosingLeftovers, WithGame: false, WithLeftovers: true, _holder));
        LiveSessionRule.EndingHeldBy(Held(), null).Ending!.HeldBy.ShouldBeNull();
        LiveSessionRule.EndingHeldBy(Playing(), _holder).ShouldBe(Playing(), "nobody is ending the session");
    }

    [Fact]
    public void The_last_stage_still_knows_what_had_to_close_and_what_did_not()
    {
        LiveSession last = LiveSessionRule.EndingReached(Held(), EndSessionStage.EndingStream);

        last.Ending.ShouldBe(Held().Ending! with { Stage = EndSessionStage.EndingStream });
        Ending(EndSessionStage.EndingStream).Ending!.WithLeftovers.ShouldBeFalse();
    }

    [Fact]
    public void A_question_about_fewer_programs_keeps_its_time_and_one_answered_does_not_come_back()
    {
        LiveHolder left = new(_charlie, "Delta");

        LiveSessionRule.EndingAsksAbout(Held(), left).Ending!.HeldBy.ShouldBe(left with { Question = _holder.Question });
        LiveSessionRule.EndingAsksAbout(LiveSessionRule.EndingAnswered(Held()), left with { Question = _holder.Question }).Ending!.HeldBy.ShouldBe(left);
        LiveSessionRule.EndingAsksAbout(Ending(), left).ShouldBe(Ending());
        LiveSessionRule.EndingAsksAbout(Playing(), left).ShouldBe(Playing());
    }

    [Fact]
    public void An_answer_takes_the_question_away_and_keeps_the_name()
    {
        LiveSessionRule.EndingAnswered(Held()).Ending!.HeldBy.ShouldBe(_holder with { Question = null });
        LiveSessionRule.EndingAnswered(Ending()).ShouldBe(Ending());
        LiveSessionRule.EndingAnswered(Playing()).ShouldBe(Playing());
    }
}

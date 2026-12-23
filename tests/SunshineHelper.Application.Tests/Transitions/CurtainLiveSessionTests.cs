using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Pause;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>REF9b (ADR 0069): what the curtain notes about the window of the game and about the end of the session, for the
/// parts of the app that do not hear its events.</summary>
public sealed class CurtainLiveSessionTests : CurtainServiceTest
{
    private LiveGameWindow? Window => _live.Current.Game.Window;

    [Fact]
    public void The_window_of_the_game_is_known_from_the_moment_the_curtain_leaves_until_after_it_went()
    {
        StreamingWithoutCurtain();
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));
        Notice("starting");
        _env.Focus(_game);
        _service.Tick();
        Window.ShouldBeNull("one reading is not enough: the curtain is still up");

        _service.Tick();
        Window.ShouldBe(new LiveGameWindow(_game, 2000));

        _env.Focus(_playnite);
        _time.Now += TimeSpan.FromSeconds(3);
        _windowGone!();
        Window.ShouldBe(new LiveGameWindow(_game, 2000, GoneAt: _time.Now));

        ProcessIdentity again = _env.Start(201, "Charlie", _time.Now);
        _env.Focus(again);
        _service.Tick();
        Window.ShouldBe(new LiveGameWindow(again, 2010));
    }

    [Theory]
    [InlineData("stopped")]
    [InlineData("cancelled")]
    [InlineData("close")]
    [InlineData("ending")]
    [InlineData("stream ended")]
    public void When_nobody_watches_the_game_any_more_its_window_is_unknown_and_not_gone(string what)
    {
        GameInFrontAfterStart();
        _env.Focus(_playnite);
        switch (what)
        {
            case "close":
                _service.CloseStarted("Delta", "Charlie");
                break;
            case "ending":
                _service.EndSessionStage(EndSessionStage.ClosingGame);
                break;
            case "stream ended":
                _service.StreamEnded();
                break;
            default:
                Notice(what);
                break;
        }

        Window.ShouldBeNull();
        _watches[^1].ShouldBe("stop");
    }

    [Fact]
    public void With_the_curtain_off_in_the_profile_nobody_watches_the_game()
    {
        Connect(new() { Show = false });
        Notice("starting");
        _env.Focus(_game);
        TickTwice();

        Window.ShouldBeNull();
        _watches.ShouldBeEmpty();
    }

    [Fact]
    public void How_far_the_end_of_the_session_is_lasts_until_it_finishes_even_after_the_stream()
    {
        StreamingWithoutCurtain();
        _service.EndSessionStage(EndSessionStage.ClosingGame);
        _live.Current.Ending.ShouldBe(new LiveEnding(EndSessionStage.ClosingGame, WithGame: true));

        _service.EndSessionStage(EndSessionStage.ClosingPlaynite);
        _service.StreamEnded();
        _live.Current.Ending.ShouldBe(new LiveEnding(EndSessionStage.ClosingPlaynite, WithGame: true));

        _service.EndSessionFinished(EndSessionResult.Ended);
        _live.Current.Ending.ShouldBeNull();
    }

    // Closing a game runs on another thread: its note can fall between any two events of the curtain.
    [Fact]
    public void A_request_noted_by_who_closes_the_game_changes_nothing_in_the_curtain_and_the_curtain_keeps_it()
    {
        GameInFrontAfterStart();
        _live.CloseRequested(_game, _time.Now);
        Window.ShouldBe(new LiveGameWindow(_game, 2000));

        _service.CloseStarted("Delta", "Charlie");
        Notice("stopped");
        _env.Focus(_playnite);
        _service.CloseSettled(gone: true);
        _service.StreamEnded();

        _live.Current.Game.CloseRequest.ShouldBe(new LiveCloseRequest(_game, _start));
        _service.IsActive.ShouldBeFalse();
        _view!.Kind.ShouldBe(CurtainKind.Close);
    }
}

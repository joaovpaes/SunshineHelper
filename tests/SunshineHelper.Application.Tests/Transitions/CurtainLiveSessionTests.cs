using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Pause;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>REF9 (ADR 0069): what the curtain notes about the window of the game, the end of the session, the stores and itself,
/// for the parts of the app that do not hear its events.</summary>
public sealed class CurtainLiveSessionTests : CurtainServiceTest
{
    private LiveGameWindow? Window => _live.Current.Game.Window;

    private bool CurtainUp => _live.Current.Screens.HasFlag(LiveScreens.Curtain);

    private static LiveStoreFacts Steam(LiveStorePlace? place) => new(CurtainLauncher.Steam, 3000, place);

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

    // The card that waits for the controller only shows after the curtain left.
    [Fact]
    public void The_curtain_is_known_to_be_up_until_it_leaves_also_while_it_is_pulled_back()
    {
        CurtainUp.ShouldBeFalse();
        Connect();
        CurtainUp.ShouldBeTrue();

        _env.Focus(_playnite);
        _service.Tick();
        CurtainUp.ShouldBeTrue("one reading is not enough");
        _service.Tick();
        CurtainUp.ShouldBeFalse();

        Notice("starting");
        KeepSteamInFront();
        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.A);
        _screen[^1].ShouldBe("retracted");
        CurtainUp.ShouldBeTrue();
    }

    [Fact]
    public void The_curtain_of_an_ending_session_is_still_up_after_the_stream()
    {
        StreamingWithoutCurtain();
        _service.EndSessionStage(EndSessionStage.EndingStream);

        _service.StreamEnded();
        CurtainUp.ShouldBeTrue();

        _time.Now += CurtainTimings.Default.EndTail;
        _service.Tick();
        CurtainUp.ShouldBeFalse();
    }

    [Fact]
    public void With_the_curtain_off_in_the_profile_it_never_counts_as_up()
    {
        Connect(new() { Show = false });
        Notice("starting");
        _service.CloseStarted("Delta");

        CurtainUp.ShouldBeFalse();
    }

    [Fact]
    public void A_store_goes_from_hidden_to_in_front_when_the_person_is_asked_and_then_nobody_knows()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_env.Start(300, "steam", _start));
        _service.Tick();
        _live.Current.Store.ShouldBe(Steam(LiveStorePlace.Hidden));

        _env.Focus(_playnite);
        _service.Tick();
        _live.Current.Store.ShouldBe(Steam(LiveStorePlace.Hidden), "it stays where it was put");

        KeepSteamInFront();
        _view!.Attention.ShouldBe(CurtainLauncher.Steam);
        _live.Current.Store.ShouldBe(Steam(LiveStorePlace.InFront));

        _env.Focus(_playnite);
        _service.Tick();
        _live.Current.Store.ShouldBe(Steam(null), "the person closed it, minimized it, or opened something else");
    }

    [Theory]
    [InlineData(true, LiveStorePlace.InFront)]
    [InlineData(false, LiveStorePlace.Hidden)]
    public void A_hidden_store_the_person_asked_to_see_is_in_front_only_if_Windows_brought_it(bool works, LiveStorePlace place)
    {
        _restoreWorks = works;
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_env.Start(300, "steam", _start));
        _service.Tick();
        _env.Focus(_playnite);
        _time.Now += CurtainTimings.Default.LauncherQuiet;
        _service.Tick();
        _live.Current.Store.ShouldBe(Steam(LiveStorePlace.Hidden));

        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.A);

        _live.Current.Store.ShouldBe(Steam(place));
    }

    [Fact]
    public void A_store_in_front_when_the_curtain_gives_up_is_not_known_any_more()
    {
        Connect();
        KeepSteamInFront();
        _live.Current.Store.ShouldBe(Steam(LiveStorePlace.InFront));

        _time.Now += CurtainTimings.Default.Connect;
        _service.Tick();

        _screen[^1].ShouldBe("hide");
        _live.Current.Store.ShouldBe(Steam(null));
    }

    // P13: the front is read four times a second.
    [Fact]
    public void A_store_that_refuses_to_leave_the_front_makes_one_line_and_not_one_for_each_reading()
    {
        _minimizeWorks = false;
        StreamingWithoutCurtain();
        Notice("starting");
        _log.Coded.Clear();
        _env.Focus(_env.Start(300, "steam", _start));

        for (int i = 0; i < 5; i++)
        {
            _service.Tick();
        }

        _minimized.ShouldBe(5);
        _log.Lines(DiagnosticEvents.LiveSessionChanged).Length.ShouldBe(1);
    }
}

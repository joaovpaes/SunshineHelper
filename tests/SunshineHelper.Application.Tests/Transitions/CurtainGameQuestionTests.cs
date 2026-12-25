using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.CloseGame;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>The curtain asks about a game that does not leave (CE1b and CE1c): what it shows, which buttons answer, and the whole
/// way with whoever closes the game.</summary>
public sealed class CurtainGameQuestionTests : CurtainServiceTest
{
    private readonly List<string> _answers = [];

    public CurtainGameQuestionTests() => _service.GameAnswered += (process, answer) =>
    {
        _answers.Add(process.Name + ":" + answer);
        _live.GameAskedAbout(process, question: null);
    };

    private LiveGameQuestion StillOpenUntil(double seconds) => new(GameQuestion.StillOpen, _time.Now.AddSeconds(seconds));

    private void Asking()
    {
        StreamingWithoutCurtain();
        _env.Focus(_game);
        _service.CloseStarted("Delta");
        _live.CloseRequested(_game, _time.Now);
        _time.Now += TimeSpan.FromSeconds(5);
        _service.CloseSettled(false, stillClosing: true);
        _time.Now += TimeSpan.FromSeconds(11);
        _live.GameAskedAbout(_game, StillOpenUntil(29));
        _service.Tick();
    }

    /// <summary>The buttons, some time after the question showed up.</summary>
    private void Press(GamepadButtons buttons, double after = 2)
    {
        _service.Buttons(GamepadButtons.None);
        _time.Now += TimeSpan.FromSeconds(after);
        _service.Buttons(buttons);
    }

    [Fact]
    public void The_question_is_drawn_and_the_controller_is_read()
    {
        Asking();

        _screen.ShouldBe(["show", "update"]);
        _view!.AboutGame.ShouldBe(GameQuestion.StillOpen);
        _view.Attention.ShouldBeNull();
        _service.NeedsController.ShouldBeTrue();
        _service.Tick();
        _screen.Count.ShouldBe(2, "nothing changed");
    }

    [Fact]
    public void A_ends_the_game_and_the_curtain_stays()
    {
        Asking();

        Press(GamepadButtons.A);

        _answers.ShouldBe(["Charlie:End"]);
        _view!.AboutGame.ShouldBeNull();
        _screen[^1].ShouldBe("update");
        _service.IsActive.ShouldBeTrue();
        _service.NeedsController.ShouldBeFalse();
    }

    [Fact]
    public void B_takes_the_curtain_away_without_moving_a_game_already_in_front()
    {
        Asking();
        _env.Calls.Clear();

        Press(GamepadButtons.B);

        _answers.ShouldBe(["Charlie:Leave"]);
        _screen[^1].ShouldBe("hide");
        _env.Calls.ShouldNotContain(call => call.StartsWith("front:", StringComparison.Ordinal));
    }

    [Fact]
    public void B_brings_a_game_that_is_behind_Playnite_to_the_front()
    {
        Asking();
        _env.Focus(_playnite);
        _covers = false; // Its "game running" screen: not the target.
        _service.Tick();

        Press(GamepadButtons.B);

        _env.Calls.ShouldContain("front:Charlie");
    }

    [Fact]
    public void Both_buttons_together_do_not_end_the_game()
    {
        Asking();

        Press(GamepadButtons.A | GamepadButtons.B);

        _answers.ShouldBe(["Charlie:Leave"]);
    }

    // D-CORTINA-RESPONDE-NO-OVERLAY: an A meant for the overlay would end the game.
    [Fact]
    public void With_the_overlay_open_no_button_ends_the_game()
    {
        Asking();
        _live.ScreenChanged(LiveScreens.Overlay, shown: true);

        Press(GamepadButtons.A);

        _answers.ShouldBeEmpty();
        _live.ScreenChanged(LiveScreens.Overlay, shown: false);
        Press(GamepadButtons.A);
        _answers.ShouldBe(["Charlie:End"]);
    }

    // The game still reads the controller behind the curtain: a press meant for it must not end it.
    [Fact]
    public void A_button_pressed_as_the_question_shows_up_does_not_answer()
    {
        Asking();

        Press(GamepadButtons.A, after: 0.9);
        _answers.ShouldBeEmpty();

        _time.Now += TimeSpan.FromSeconds(1);
        _service.Buttons(GamepadButtons.A);
        _answers.ShouldBeEmpty("still the same press");
        Press(GamepadButtons.A);
        _answers.ShouldBe(["Charlie:End"]);
    }

    [Theory]
    [InlineData(GamepadButtons.X)]
    [InlineData(GamepadButtons.Y)]
    [InlineData(GamepadButtons.Start)]
    public void Other_buttons_do_not_answer(GamepadButtons button)
    {
        Asking();

        Press(button);

        _answers.ShouldBeEmpty();
        _view!.AboutGame.ShouldBe(GameQuestion.StillOpen);
    }

    [Fact]
    public void A_press_after_the_game_lost_its_window_answers_nothing()
    {
        Asking();
        _live.GameAskedAbout(_game, question: null);

        Press(GamepadButtons.A);

        _answers.ShouldBeEmpty();
        _service.Tick();
        _view!.AboutGame.ShouldBeNull();
        _service.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void Without_an_answer_the_curtain_leaves_at_45_seconds_with_no_warning()
    {
        Asking();

        _time.Now += TimeSpan.FromSeconds(29);
        _service.Tick();

        _screen[^1].ShouldBe("hide");
        _screen.ShouldNotContain("timeout");
        _answers.ShouldBeEmpty();
    }

    [Fact]
    public void A_question_of_the_game_itself_is_shown_instead_of_ours()
    {
        StreamingWithoutCurtain();
        _env.Focus(_game);
        _service.CloseStarted("Delta");
        _live.CloseRequested(_game, _time.Now);
        _live.GameAskedAbout(_game, StillOpenUntil(29));
        _question = true;

        _service.Tick();

        _screen.ShouldBe(["show", "hide"]);
    }

    [Theory]
    [InlineData(GamepadButtons.A, false)]
    [InlineData(GamepadButtons.B, true)]
    public async Task From_the_combo_to_Playnite_or_back_to_the_game(GamepadButtons answer, bool gameRuns)
    {
        StreamingWithoutCurtain();
        (CloseGameService closer, _, SteppedWaits waits) = WhoClosesGames();
        _env.Focus(_game);

        Task<CloseGameOutcome> round = closer.HandleComboAsync(TestContext.Current.CancellationToken);
        waits.Advance(5);
        (await round.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).OnCurtain.ShouldBeTrue();
        waits.Advance(11);
        _service.Tick();
        _view!.AboutGame.ShouldBe(GameQuestion.StillOpen);
        Press(answer);
        await SettledAsync(closer);

        _env.Running.Contains(_game).ShouldBe(gameRuns);
        _service.IsActive.ShouldBe(!gameRuns);
        _env.Focus(_playnite);
        TickTwice();
        _screen[^1].ShouldBe("hide");
    }

    // The person left by the game's own menu; Playnite shows its "game running" screen, which is not the target.
    [Theory]
    [InlineData(GamepadButtons.A, false)]
    [InlineData(GamepadButtons.B, true)]
    public async Task From_the_menu_of_a_stuck_game_to_Playnite(GamepadButtons answer, bool gameRuns)
    {
        GameInFrontAfterStart();
        (CloseGameService closer, _, SteppedWaits waits) = WhoClosesGames();
        Task following = Task.CompletedTask;
        _service.GameLeftAlone += process => following = closer.FollowLeftAsync(process, TestContext.Current.CancellationToken);
        LeavesByItsMenu();
        await following;
        waits.Advance(44);
        _service.Tick();
        _view!.AboutGame.ShouldBeNull();
        _service.IsActive.ShouldBeTrue();
        waits.Advance(2);
        _service.Tick();
        _view.AboutGame.ShouldBe(GameQuestion.Stuck);
        _view.Kind.ShouldBe(CurtainKind.GameEnded);
        _env.Calls.Clear();

        Press(answer);
        await SettledAsync(closer);

        _env.Running.Contains(_game).ShouldBe(gameRuns);
        _env.Calls.ShouldContain("front:Playnite.FullscreenApp");
        _service.IsActive.ShouldBe(!gameRuns);
        if (!gameRuns)
        {
            Notice("stopped");
            _time.Now += CurtainService.RunningScreenFade;
        }

        _covers = true;
        TickTwice();
        _screen[^1].ShouldBe("hide");
        _screen.ShouldNotContain("timeout");
    }

    [Theory]
    [InlineData(GamepadButtons.A, EndSessionResult.Ended)]
    [InlineData(GamepadButtons.B, EndSessionResult.GameKept)]
    public async Task From_ending_the_session_to_its_end_or_back_to_the_game(GamepadButtons answer, EndSessionResult expected)
    {
        StreamingWithoutCurtain();
        (_, EndSessionService ending, SteppedWaits waits) = WhoClosesGames();
        ending.StageChanged += _service.EndSessionStage;
        ending.Finished += _service.EndSessionFinished;
        _env.Focus(_game);

        Task<EndSessionOutcome> end = ending.EndAsync(TestContext.Current.CancellationToken);
        waits.Advance(16);
        _service.Tick();
        _view!.Kind.ShouldBe(CurtainKind.EndSession);
        _view.AboutGame.ShouldBe(GameQuestion.StillOpen);
        Press(answer);

        (await end.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).Result.ShouldBe(expected);
        _env.Running.Contains(_game).ShouldBe(expected == EndSessionResult.GameKept);
        _service.IsActive.ShouldBe(expected == EndSessionResult.Ended);
    }

    [Fact]
    public void A_game_that_left_by_its_menu_is_told_once()
    {
        GameInFrontAfterStart();
        List<string> left = [];
        _service.GameLeftAlone += process => left.Add(process.Name);

        LeavesByItsMenu();

        left.ShouldBe(["Charlie"]);
        _view!.Kind.ShouldBe(CurtainKind.GameEnded);
    }

    // A game that hides one window and keeps another one in front did not leave.
    [Fact]
    public void A_window_that_goes_with_the_game_still_in_front_is_not_told()
    {
        GameInFrontAfterStart();
        List<string> left = [];
        _service.GameLeftAlone += process => left.Add(process.Name);

        _windowGone!();

        left.ShouldBeEmpty();
    }

    // The person sees the game, answers what it asks, and then it leaves: like leaving by its own menu.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_game_seen_after_the_question_is_watched_again(bool answered)
    {
        Asking();
        List<string> left = [];
        _service.GameLeftAlone += process => left.Add(process.Name);
        if (answered)
        {
            Press(GamepadButtons.B);
        }
        else
        {
            _time.Now += TimeSpan.FromSeconds(29);
            _service.Tick();
        }

        _service.IsActive.ShouldBeFalse();
        _live.Current.Game.CloseRequest.ShouldBeNull("the request is over");
        LeavesByItsMenu();

        left.ShouldBe(["Charlie"]);
        _view!.Kind.ShouldBe(CurtainKind.GameEnded);
    }

    // Nobody knows which window it comes back with.
    [Fact]
    public void A_game_that_was_behind_Playnite_is_not_watched()
    {
        Asking();
        _env.Focus(_playnite);
        _covers = false;
        _service.Tick();
        _watches.Clear();

        Press(GamepadButtons.B);

        _watches.ShouldBeEmpty();
    }

    // Ending the session already follows the game it asked to close.
    [Fact]
    public void A_window_that_goes_while_the_session_ends_is_not_told()
    {
        GameInFrontAfterStart();
        List<string> left = [];
        _service.GameLeftAlone += process => left.Add(process.Name);
        _service.EndSessionStage(EndSessionStage.ClosingGame);

        LeavesByItsMenu();

        left.ShouldBeEmpty();
        _view!.Kind.ShouldBe(CurtainKind.EndSession);
    }

    private void LeavesByItsMenu()
    {
        _env.WithoutWindow.Add(_game.Id);
        _fakes.Search.InFolder.Clear();
        _env.Focus(_playnite);
        _covers = false;
        _windowGone!();
    }

    private static Task SettledAsync(CloseGameService closer) => closer.Settling.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

    /// <summary>The real ones, on the clock of the test, connected to the curtain as the app does.</summary>
    private (CloseGameService Closer, EndSessionService Ending, SteppedWaits Waits) WhoClosesGames()
    {
        var waits = new SteppedWaits(_env, _time);
        _env.Waits = waits;
        _settings.Current = _settings.Current with
        {
            Features = new FeatureSettings().With(FeatureCatalog.EndStuckGameKey, true),
            Controller = new ControllerSettings { CloseGame = new CloseGameSettings { Enabled = true } },
        };
        var store = new FakeSessionSnapshotStore
        {
            Content = SessionSnapshotSerializer.Serialize(
                SessionSnapshot.Create("sessao-1", BootIdentity.Unknown, _start.AddSeconds(-1), [], "tv-4k", "Sala").WithState(SessionState.Applied)),
        };
        var leaving = new LeavingGameWait(_env, _env, _env, _fakes.Search, _settings, _live, () => null, _time, _log);
        var closer = new CloseGameService(_env, _env, _settings, new SessionStatusReader(store), _live, _time, _log, _env, leaving);
        closer.Closing += process => _service.CloseStarted("Delta", process);
        closer.Closed += result => _service.CloseSettled(
            result is CloseGameResult.Closed or CloseGameResult.Forced, stillClosing: result == CloseGameResult.AwaitingConfirmation);
        _service.GameAnswered += leaving.Answer;
        _fakes.Record(@"C:\Games\Delta");
        if (_fakes.Search.InFolder.Count == 0)
        {
            _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));
        }

        var ending = new EndSessionService(
            _fakes.NewCloser(_env, _settings, _live, _time, leaving), new FakePlaynite(), new FakeSignal(), new SessionStatusReader(store), _time, (_, _) => Task.CompletedTask, _log);
        return (closer, ending, waits);
    }
}

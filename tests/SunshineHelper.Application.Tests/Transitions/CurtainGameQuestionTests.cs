using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.CloseGame;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>The curtain asks about the game that was asked to close and still has its window (CE1b): what it shows, which buttons
/// answer, and the whole way with whoever closes the game.</summary>
public sealed class CurtainGameQuestionTests : CurtainServiceTest
{
    private readonly List<string> _answers = [];

    public CurtainGameQuestionTests() => _service.GameAnswered += (process, answer) =>
    {
        _answers.Add(process.Name + ":" + answer);
        _live.GameAskedAbout(process, asking: false);
    };

    private void Asking()
    {
        StreamingWithoutCurtain();
        _env.Focus(_game);
        _service.CloseStarted("Delta");
        _live.CloseRequested(_game, _time.Now);
        _time.Now += TimeSpan.FromSeconds(5);
        _service.CloseSettled(false, stillClosing: true);
        _time.Now += TimeSpan.FromSeconds(11);
        _live.GameAskedAbout(_game, asking: true);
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
        _view!.GameStillOpen.ShouldBeTrue();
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
        _view!.GameStillOpen.ShouldBeFalse();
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

        _answers.ShouldBe(["Charlie:See"]);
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

        _answers.ShouldBe(["Charlie:See"]);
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
        _view!.GameStillOpen.ShouldBeTrue();
    }

    [Fact]
    public void A_press_after_the_game_lost_its_window_answers_nothing()
    {
        Asking();
        _live.GameAskedAbout(_game, asking: false);

        Press(GamepadButtons.A);

        _answers.ShouldBeEmpty();
        _service.Tick();
        _view!.GameStillOpen.ShouldBeFalse();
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
        _live.GameAskedAbout(_game, asking: true);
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
        _env.Focus(_game);

        Task<CloseGameOutcome> round = closer.HandleComboAsync(TestContext.Current.CancellationToken);
        waits.Advance(5);
        (await round.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).OnCurtain.ShouldBeTrue();
        waits.Advance(11);
        _service.Tick();
        _view!.GameStillOpen.ShouldBeTrue();
        Press(answer);
        await closer.Settling.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        _env.Running.Contains(_game).ShouldBe(gameRuns);
        _service.IsActive.ShouldBe(!gameRuns);
        _env.Focus(_playnite);
        TickTwice();
        _screen[^1].ShouldBe("hide");
    }
}

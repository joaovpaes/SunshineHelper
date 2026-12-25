using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>CE3b: the curtain of an ending session shows and asks about what keeps the stream open, and says when the stream does not
/// end (addendum CE3 of ADR 0068).</summary>
public sealed class CurtainLeftoversTests : CurtainServiceTest
{
    private readonly List<GameAnswer> _answers = [];
    private readonly ProcessIdentity _editor;

    public CurtainLeftoversTests()
    {
        SwitchIs(true);
        _editor = _env.Start(700, "editor", _start);
        _service.HolderAnswered += answer =>
        {
            _answers.Add(answer);
            _live.EndingAnswered();
        };
    }

    private void SwitchIs(bool on) => _settings.Current = Settings() with { Features = new FeatureSettings().With(FeatureCatalog.EndLeftoversKey, on) };

    /// <summary>A game and Playnite closed, and the editor did not.</summary>
    private void Closing()
    {
        StreamingWithoutCurtain();
        _service.EndSessionStage(EndSessionStage.ClosingGame);
        _service.EndSessionStage(EndSessionStage.ClosingPlaynite);
        _env.Foreground = ForegroundWindow.Nothing;
        _live.EndingHeldBy(new LiveHolder(_editor, "editor"));
        _service.EndSessionStage(EndSessionStage.ClosingLeftovers);
    }

    private void LeavingByPlaynite()
    {
        WatchingPlaynite();
        SwitchIs(true);
        PlayniteCloses();
    }

    private void Asking()
    {
        Closing();
        _time.Now += TimeSpan.FromSeconds(15);
        _live.EndingHeldBy(new LiveHolder(_editor, "editor", Question: new LiveGameQuestion(GameQuestion.HoldsStream, _time.Now.AddSeconds(30))));
        _service.Tick();
    }

    private void Ended()
    {
        _service.EndSessionStage(EndSessionStage.EndingStream);
        _service.EndSessionFinished(EndSessionResult.Ended);
    }

    private void TickAfter(double seconds)
    {
        _time.Now += TimeSpan.FromSeconds(seconds);
        _service.Tick();
    }

    private void Press(GamepadButtons buttons)
    {
        _service.Buttons(GamepadButtons.None);
        _time.Now += TimeSpan.FromSeconds(2);
        _service.Buttons(buttons);
    }

    [Fact]
    public void What_is_closing_has_a_step_of_its_own_with_its_name()
    {
        Closing();

        Steps().ShouldBe(["GameClosed:Done", "PlayniteClosed:Done", "ClosingLeftover:Running", "EndingStream:Pending"]);
        _view!.HeldBy!.Name.ShouldBe("editor");

        _live.EndingHeldBy(null);
        Ended();
        Steps().ShouldBe(["GameClosed:Done", "PlayniteClosed:Done", "LeftoversClosed:Done", "EndingStream:Running"]);
    }

    [Fact]
    public void The_question_is_drawn_once_and_the_controller_is_read()
    {
        Asking();
        _screen.Clear();

        _view!.AboutGame.ShouldBe(GameQuestion.HoldsStream);
        _service.NeedsController.ShouldBeTrue();
        _service.Tick();
        _screen.ShouldBeEmpty();
        _log.Lines(DiagnosticEvents.CurtainGameAsked).ShouldBe(["a program keeps the stream open: asking whether to end it"]);
    }

    [Fact]
    public void A_ends_it_and_the_curtain_stays_until_the_stream_is_over()
    {
        Asking();

        Press(GamepadButtons.A);

        _answers.ShouldBe([GameAnswer.End]);
        _view!.AboutGame.ShouldBeNull();
        _service.Tick();
        _view.AboutGame.ShouldBeNull("the question is not asked again");
        Ended();
        _service.StreamEnded();
        TickAfter(2);
        _screen[^1].ShouldBe("hide");
        _screen.ShouldNotContain("timeout");
    }

    [Fact]
    public void B_shows_the_screen_with_the_program_in_front_and_the_mouse()
    {
        Asking();
        _env.Calls.Clear();

        Press(GamepadButtons.B);
        _service.EndSessionFinished(EndSessionResult.StreamKept);

        _answers.ShouldBe([GameAnswer.Leave]);
        _screen[^1].ShouldBe("hide");
        _env.Calls.ShouldContain("front:editor");
        _log.Lines(DiagnosticEvents.CursorChanged)[^1].ShouldBe("cursor: shown while a window waits for the person");
        _live.Current.Ending.ShouldBeNull();
    }

    [Theory]
    [InlineData(GamepadButtons.A | GamepadButtons.B, GameAnswer.Leave)]
    [InlineData(GamepadButtons.X, null)]
    public void Both_together_end_nobody_and_other_buttons_do_not_answer(GamepadButtons pressed, GameAnswer? answer)
    {
        Asking();

        Press(pressed);

        _answers.ShouldBe(answer is { } one ? [one] : []);
    }

    [Fact]
    public void With_the_overlay_open_or_the_question_over_no_button_answers()
    {
        Asking();
        _live.ScreenChanged(LiveScreens.Overlay, shown: true);
        Press(GamepadButtons.A);
        _live.ScreenChanged(LiveScreens.Overlay, shown: false);
        _live.EndingAnswered();
        Press(GamepadButtons.A);

        _answers.ShouldBeEmpty();
    }

    [Fact]
    public void Without_an_answer_the_curtain_goes_on_and_then_says_the_stream_did_not_end()
    {
        Asking();

        TickAfter(30);
        _service.Tick();
        _service.IsActive.ShouldBeTrue();
        _view!.AboutGame.ShouldBeNull();
        _live.EndingAnswered();
        Ended();
        TickAfter(14.75);
        _view.Exit.ShouldBeNull();
        TickAfter(0.25);

        _view.Exit.ShouldBe(CurtainExit.SeeScreen);
        _view.HeldBy!.Name.ShouldBe("editor");
        Steps().ShouldBe(["GameClosed:Done", "PlayniteClosed:Done", "EndingStream:Running"]);
    }

    // The defect itself (D-ENCERRAR-NAO-TERMINA): the curtain stayed up with nothing to do for 37 s.
    [Fact]
    public void A_stream_that_does_not_end_has_a_way_out_on_B()
    {
        Closing();
        _live.EndingHeldBy(null);
        Ended();
        TickAfter(15);
        _service.NeedsController.ShouldBeTrue();

        Press(GamepadButtons.B);

        _screen[^1].ShouldBe("hide");
        _answers.ShouldBeEmpty();
        _log.Lines(DiagnosticEvents.CurtainExit).ShouldBe(["shows the way out (EndSession)", "the person asked to see the screen (B)"]);
        _log.Lines(DiagnosticEvents.CursorChanged)[^1].ShouldBe("cursor: shown while a window waits for the person");
    }

    [Fact]
    public void The_person_who_leaves_by_Moonlight_takes_the_question_and_the_curtain()
    {
        Asking();

        _service.StreamEnded();
        _live.EndingAnswered();
        TickAfter(1);
        _service.IsActive.ShouldBeTrue("the picture still reaches the device for a moment");
        TickAfter(1);

        _screen[^1].ShouldBe("hide");
    }

    // The stages used to share 90 s: now a slow one does not take the time of the others.
    [Fact]
    public void A_long_way_through_the_stages_does_not_end_the_curtain()
    {
        StreamingWithoutCurtain();
        _service.EndSessionStage(EndSessionStage.ClosingGame);
        TickAfter(60);
        _service.EndSessionStage(EndSessionStage.ClosingPlaynite);
        TickAfter(60);

        _service.IsActive.ShouldBeTrue();
        TickAfter(30);
        _screen[^2..].ShouldBe(["timeout", "hide"]);
    }

    [Fact]
    public void With_the_switch_off_the_curtain_ends_as_before()
    {
        SwitchIs(false);
        StreamingWithoutCurtain();
        _service.EndSessionStage(EndSessionStage.ClosingPlaynite);
        Ended();

        TickAfter(89);
        _view!.Exit.ShouldBeNull();
        _service.NeedsController.ShouldBeFalse();
        TickAfter(1);
        _screen[^2..].ShouldBe(["timeout", "hide"]);
    }

    // CE3c: the person left by Playnite's own menu, and its curtain goes on without leaving the screen.
    [Fact]
    public void Leaving_by_Playnites_menu_goes_on_to_what_is_left_and_asks_too()
    {
        LeavingByPlaynite();
        _time.Now += TimeSpan.FromSeconds(9);

        _service.EndSessionStage(EndSessionStage.ClosingPlaynite);
        _screen.ShouldBe(["show", "update"]);
        Steps().ShouldBe(["ClosingPlaynite:Running", "EndingStream:Pending"], "what the person reads is the same as before");

        _live.EndingHeldBy(new LiveHolder(_editor, "editor"));
        _service.EndSessionStage(EndSessionStage.ClosingLeftovers);
        Steps().ShouldBe(["PlayniteClosed:Done", "ClosingLeftover:Running", "EndingStream:Pending"]);

        // Past the 30 s that curtain had.
        TickAfter(25);
        _service.IsActive.ShouldBeTrue();
        _live.EndingHeldBy(new LiveHolder(_editor, "editor", Question: new LiveGameQuestion(GameQuestion.HoldsStream, _time.Now.AddSeconds(30))));
        _service.Tick();
        Press(GamepadButtons.A);

        _answers.ShouldBe([GameAnswer.End]);
        _screen.ShouldNotContain("hide");
    }

    [Fact]
    public void Leaving_by_Playnites_menu_the_curtain_also_says_that_the_stream_did_not_end()
    {
        LeavingByPlaynite();
        _service.EndSessionStage(EndSessionStage.ClosingPlaynite);
        Ended();

        TickAfter(15);

        _view!.Exit.ShouldBe(CurtainExit.SeeScreen);
    }

    // The stream went on, and the person opened Playnite again and ended the session once more.
    [Fact]
    public void Another_ending_in_the_same_stream_brings_the_curtain_back()
    {
        Closing();
        Ended();
        TickAfter(15);
        Press(GamepadButtons.B);

        _service.EndSessionStage(EndSessionStage.ClosingPlaynite);

        _screen[^1].ShouldBe("show");
        Steps().ShouldBe(["ClosingPlaynite:Running", "EndingStream:Pending"]);
    }
}

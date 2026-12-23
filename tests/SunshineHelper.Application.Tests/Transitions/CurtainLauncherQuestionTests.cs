using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Pause;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>REF8: a store in the way, the question about it, and the mouse pointer lent while the person answers.</summary>
public sealed class CurtainLauncherQuestionTests : CurtainServiceTest
{
    [Fact]
    public void The_log_tells_the_visit_of_a_store_once_and_the_answer_B()
    {
        AskAboutSteam();
        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.B);

        _minimized.ShouldBeGreaterThan(1);
        _log.Lines(DiagnosticEvents.CurtainLauncher).ShouldBe(["minimized Steam", "asking about Steam", "keeps waiting (B)"]);
    }

    [Theory]
    [InlineData(true, "minimized Steam", "restored Steam")]
    [InlineData(false, "could not minimize Steam", "could not restore Steam")]
    public void The_log_tells_what_Windows_did_with_the_window_of_the_store(bool works, string minimized, string restored)
    {
        _minimizeWorks = works;
        _restoreWorks = works;
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_env.Start(300, "steam", _start));
        _service.Tick();
        _env.Focus(_playnite);
        _time.Now += CurtainTimings.Default.LauncherQuiet;
        _service.Tick();
        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.A);

        _log.Lines(DiagnosticEvents.CurtainLauncher).ShouldBe(
            [minimized, "asking about Steam (hidden, no game yet)", "pulled back to show the launcher (A)", restored]);
    }

    [Fact]
    public void Without_a_question_the_buttons_do_nothing()
    {
        StreamingWithoutCurtain();
        Notice("starting");

        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.B);

        _log.Lines(DiagnosticEvents.CurtainLauncher).ShouldBeEmpty();
        _screen.ShouldBe(["show"]);
    }

    [Fact]
    public void A_button_held_since_before_the_second_question_does_not_answer_it()
    {
        AskAboutSteam();
        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.B);
        Notice("starting");
        KeepSteamInFront();
        _service.NeedsController.ShouldBeTrue();

        _service.Buttons(GamepadButtons.A);

        _service.NeedsController.ShouldBeTrue();
    }

    [Fact]
    public void The_question_stays_when_the_curtain_is_drawn_again()
    {
        Connect();
        KeepSteamInFront();
        _service.Tick();

        _service.StreamApplied(true);

        _view!.Attention.ShouldBe(CurtainLauncher.Steam);
    }

    [Fact]
    public void A_game_that_shows_up_during_the_question_only_hides_the_curtain()
    {
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));
        AskAboutSteam();
        _screen.Clear();
        _env.Focus(_game);

        TickTwice();

        _screen.ShouldBe(["hide"]);
    }

    [Fact]
    public void Pulled_back_nothing_is_drawn_while_the_store_stays_in_front()
    {
        AskAboutSteam();
        _service.Buttons(GamepadButtons.None);
        _screen.Clear();

        _service.Buttons(GamepadButtons.A);
        TickTwice();

        _screen.ShouldBe(["hide", "retracted"]);
    }

    [Fact]
    public void A_store_minimized_during_a_start_does_not_bring_Playnite()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_env.Start(300, "steam", _start));

        _service.Tick();

        _minimized.ShouldBe(1);
        _env.Calls.ShouldNotContain("front:Playnite.FullscreenApp");
    }

    [Fact]
    public void A_request_for_the_front_that_fails_is_logged()
    {
        _focusing = Task.FromException<bool>(new InvalidOperationException("test"));
        Connect();
        _env.Focus(_env.Start(300, "steam", _start));

        _service.Tick();

        _log.Contains(DiagnosticLevel.Error, "bring Playnite to the front failed").ShouldBeTrue();
    }

    [Fact]
    public void After_a_question_the_next_curtain_that_leaves_keeps_the_mouse_hidden()
    {
        QuestionOfWindows();
        _cursor.State.ShouldBe(false);

        _question = false;
        _service.CloseStarted("Delta");
        _service.CloseSettled(gone: false);

        _service.IsActive.ShouldBeFalse();
        _cursor.State.ShouldBe(true);
        _log.Lines(DiagnosticEvents.CursorChanged).ShouldBe(["cursor: shown while a window waits for the person", "cursor: hidden again"]);
    }

    [Fact]
    public void The_end_of_the_stream_after_a_question_does_not_hide_the_mouse_again()
    {
        QuestionOfWindows();

        _service.StreamEnded();

        _cursor.State.ShouldBe(false);
        _log.Lines(DiagnosticEvents.CursorChanged).Length.ShouldBe(1);
    }

    [Fact]
    public void A_question_after_the_launcher_lends_the_mouse_again()
    {
        AskAboutSteam();
        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.A);
        _question = true;
        _env.Focus(_env.Start(301, "setup", _start));

        _service.Tick();

        _log.Lines(DiagnosticEvents.CursorChanged).ShouldBe(
            ["cursor: shown while a window waits for the person", "cursor: shown while a window waits for the person"]);
    }

    [Fact]
    public void A_mouse_the_person_already_shows_is_not_lent()
    {
        _cursor.Change(hidden: false);

        QuestionOfWindows();

        _cursor.State.ShouldBe(false);
        _log.Lines(DiagnosticEvents.CursorChanged).ShouldBeEmpty();
    }

    /// <summary>A question of another program takes away the curtain of a start.</summary>
    private void QuestionOfWindows()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _question = true;
        _env.Focus(_env.Start(301, "setup", _start));
        _service.Tick();
        _service.IsActive.ShouldBeFalse();
    }
}

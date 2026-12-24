using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Pause;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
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
    public void The_curtain_does_not_wait_for_Windows_to_bring_the_store()
    {
        AskToSeeAHiddenStoreThatComesLate();

        _screen[^2..].ShouldBe(["hide", "retracted"]);
        _log.Lines(DiagnosticEvents.CurtainLauncher)[^1].ShouldBe("pulled back to show the launcher (A)");
        _live.Current.Store!.Place.ShouldBe(LiveStorePlace.Hidden);

        _restoring!.SetResult(true);

        _log.Lines(DiagnosticEvents.CurtainLauncher)[^1].ShouldBe("restored Steam");
        _live.Current.Store!.Place.ShouldBe(LiveStorePlace.InFront);
    }

    [Fact]
    public void A_store_that_comes_after_the_stream_ended_is_not_part_of_the_session()
    {
        AskToSeeAHiddenStoreThatComesLate();
        _service.StreamEnded();
        LiveStoreFacts? known = _live.Current.Store;

        _restoring!.SetResult(true);

        _live.Current.Store.ShouldBe(known);
    }

    [Fact]
    public void An_error_nobody_expected_while_bringing_the_store_goes_to_the_log()
    {
        AskToSeeAHiddenStoreThatComesLate();

        _restoring!.SetException(new InvalidOperationException("broken"));

        _log.Entries.ShouldContain(entry => entry.Message.Contains("[9010] bring the launcher to the front failed", StringComparison.Ordinal));
    }

    // A game bought on Steam that also opens the program of its publisher: two stores at the same time.
    [Fact]
    public void A_brings_back_the_store_the_question_is_about_even_with_another_one_in_front()
    {
        HideSteam();
        _env.Focus(_playnite);
        _time.Now += CurtainTimings.Default.LauncherQuiet;
        _service.Tick();
        _env.Focus(_env.Start(310, "EADesktop", _start));
        _service.Tick();

        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.A);

        _restoredWindows.ShouldBe([3000]);
        _log.Lines(DiagnosticEvents.CurtainLauncher).ShouldBe(
            ["minimized Steam", "asking about Steam (hidden, no game yet)", "pulled back to show the launcher (A)", "restored Steam"]);
    }

    [Fact]
    public void The_question_is_about_the_last_store_that_was_hidden()
    {
        HideSteam();
        _env.Focus(_env.Start(310, "EADesktop", _start));
        _service.Tick();
        _env.Focus(_playnite);
        _time.Now += CurtainTimings.Default.LauncherQuiet;
        _service.Tick();
        _view!.Attention.ShouldBe(CurtainLauncher.Ea);

        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.A);

        _restoredWindows.ShouldBe([3100]);
    }

    [Fact]
    public void A_store_still_in_front_when_the_next_curtain_comes_is_the_same_visit()
    {
        HideSteam();
        _service.CloseStarted("Delta");
        _service.CloseSettled(gone: false);
        _service.IsActive.ShouldBeFalse();

        _service.CloseStarted("Delta");
        _service.Tick();
        Notice("stopped");

        LauncherLines().ShouldBe(["game from 'Steam'; launcher window in front: Steam x1"]);
    }

    [Fact]
    public void Each_game_counts_the_store_that_was_already_in_front()
    {
        HideSteam();

        Notice("starting", name: "Echo");
        _service.Tick();
        Notice("stopped", name: "Echo");

        LauncherLines().ShouldBe(["game from 'Steam'; launcher window in front: Steam x1", "game from 'Steam'; launcher window in front: Steam x1"]);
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
    public void The_question_drawn_again_is_still_about_its_store_with_another_one_in_front()
    {
        Connect();
        KeepSteamInFront();
        _env.Focus(_env.Start(310, "EADesktop", _start));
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

    // D-CORTINA-RESPONDE-NO-OVERLAY: the overlay is over the curtain and reads the same controller.
    [Theory]
    [InlineData(GamepadButtons.A)]
    [InlineData(GamepadButtons.B)]
    public void With_the_overlay_open_the_question_does_not_hear_the_controller(GamepadButtons button)
    {
        AskAboutAHiddenStore();
        _live.ScreenChanged(LiveScreens.Overlay, shown: true);

        _service.NeedsController.ShouldBeFalse();
        _service.Buttons(GamepadButtons.None);
        _service.Buttons(button);

        _view!.Attention.ShouldBe(CurtainLauncher.Steam);
        _log.Lines(DiagnosticEvents.CurtainLauncher)[^1].ShouldBe("asking about Steam (hidden, no game yet)");
    }

    // The app stops reading the controller for the curtain at whatever comes first, a reading or a tick.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_button_that_closes_the_overlay_does_not_answer_the_question_behind_it(bool tick)
    {
        AskAboutAHiddenStore();
        _service.Buttons(GamepadButtons.None);
        _live.ScreenChanged(LiveScreens.Overlay, shown: true);
        if (tick)
        {
            _service.Tick();
        }
        else
        {
            _service.Buttons(GamepadButtons.B);
        }

        _live.ScreenChanged(LiveScreens.Overlay, shown: false);
        _service.Buttons(GamepadButtons.B);
        _service.NeedsController.ShouldBeTrue("it was already held");

        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.B);
        _service.NeedsController.ShouldBeFalse();
    }

    /// <summary>The question about a store that was minimized and stayed away.</summary>
    private void AskAboutAHiddenStore()
    {
        HideSteam();
        _env.Focus(_playnite);
        _time.Now += CurtainTimings.Default.LauncherQuiet;
        _service.Tick();
        _service.NeedsController.ShouldBeTrue();
    }

    /// <summary>A on the question about a store that was hidden; Windows has not brought it yet.</summary>
    private void AskToSeeAHiddenStoreThatComesLate()
    {
        AskAboutAHiddenStore();
        _restoring = new TaskCompletionSource<bool>();
        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.A);
        _restoredWindows.ShouldBe([3000]);
    }

    /// <summary>A game start with Steam in front at one reading: the curtain asks it out of sight.</summary>
    private void HideSteam()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_env.Start(300, "steam", _start));
        _service.Tick();
        _minimized.ShouldBe(1);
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

using Shouldly;
using SunshineHelper.Application.Pause;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>A store in the way: minimized, asked about, shown when the person wants, and told in the log. The details of the question are
/// in <see cref="CurtainLauncherQuestionTests"/>.</summary>
public sealed class CurtainLauncherTests : CurtainServiceTest
{
    [Fact]
    public void A_launcher_in_the_way_is_minimized_and_never_closed()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_env.Start(300, "steamwebhelper", _start));

        _service.Tick();

        _minimized.ShouldBe(1);
        _env.Calls.ShouldNotContain(call => call.StartsWith("close:", StringComparison.Ordinal));
        _service.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void A_store_that_waits_for_Play_is_asked_about_at_once_and_not_minimized()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_env.Start(300, "Riot Client", _start));

        _service.Tick();

        _view!.Attention.ShouldBe(CurtainLauncher.Riot);
        _minimized.ShouldBe(0);
    }

    [Fact]
    public void A_shared_program_name_is_a_store_only_when_it_runs_from_the_store_folder()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_env.Start(300, "Launcher", _start));

        _service.Tick();
        _service.Tick();
        _minimized.ShouldBe(0, "some game's own launcher");
        _programs.Asked.ShouldBe(1, "one answer per program is enough");

        _programs.Owned = 301;
        _env.Focus(_env.Start(301, "Launcher", _start));
        _service.Tick();
        _minimized.ShouldBe(1);
    }

    [Fact]
    public void Minimizing_a_launcher_while_connecting_brings_Playnite_back()
    {
        Connect();
        _env.Focus(_env.Start(300, "steam", _start));

        _service.Tick();

        _env.Calls.ShouldContain("front:Playnite.FullscreenApp");
    }

    [Fact]
    public void A_launcher_that_keeps_coming_back_is_asked_about()
    {
        AskAboutSteam();

        _view!.Attention.ShouldBe(CurtainLauncher.Steam);
        _service.NeedsController.ShouldBeTrue();
        _screen[^1].ShouldBe("update");
    }

    [Fact]
    public void A_button_already_held_does_not_answer_the_question()
    {
        AskAboutSteam();

        _service.Buttons(GamepadButtons.A);
        _service.Buttons(GamepadButtons.A);

        _service.NeedsController.ShouldBeTrue();
    }

    [Fact]
    public void B_keeps_waiting_and_drops_the_question()
    {
        AskAboutSteam();

        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.B);

        _view!.Attention.ShouldBeNull();
        _service.NeedsController.ShouldBeFalse();
        _screen[^1].ShouldBe("update");
    }

    [Fact]
    public void A_shows_the_launcher_and_the_curtain_comes_back_by_itself()
    {
        AskAboutSteam();
        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.A);
        _screen.TakeLast(2).ShouldBe(["hide", "retracted"]);
        int minimized = _minimized;

        _service.Tick();
        _minimized.ShouldBe(minimized, "the person is using it");

        _env.Focus(_playnite);
        _time.Now += TimeSpan.FromSeconds(3);
        _service.Tick();

        _screen.TakeLast(2).ShouldBe(["show", "no-retracted"]);
        _view!.Attention.ShouldBeNull();
    }

    [Fact]
    public void A_hidden_store_is_asked_about_after_20_seconds_and_A_restores_its_window()
    {
        WithoutTheWayOut();
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_env.Start(300, "steam", _start));
        _service.Tick();
        _env.Focus(_playnite);

        _time.Now += TimeSpan.FromSeconds(20);
        _service.Tick();

        _view!.Attention.ShouldBe(CurtainLauncher.Steam);
        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.A);

        _restored.ShouldBe(1);
        _screen.TakeLast(2).ShouldBe(["hide", "retracted"]);
    }

    // D-LAUNCHER-SEM-MOUSE: the person was sent to a window that only the mouse can answer.
    [Fact]
    public void The_mouse_shows_only_while_the_person_deals_with_the_launcher()
    {
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));
        AskAboutSteam();
        _cursor.State.ShouldBe(true, "the controller answers the curtain's own question");
        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.A);
        _cursor.State.ShouldBe(false);

        _service.Tick();
        _cursor.State.ShouldBe(false, "the store is still in front");

        _env.Focus(_game);
        _service.Tick();
        _service.Tick();
        _service.IsActive.ShouldBeFalse();
        _cursor.State.ShouldBe(true);
        _log.Entries.Count(entry => entry.Message.StartsWith("cursor: ", StringComparison.Ordinal)).ShouldBe(2);
    }

    [Fact]
    public void A_question_of_Windows_after_the_launcher_keeps_the_mouse_until_the_next_curtain()
    {
        AskAboutSteam();
        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.A);
        _env.Focus(_env.Start(301, "setup", _start));
        _question = true;
        _service.Tick();

        _service.IsActive.ShouldBeFalse();
        _cursor.State.ShouldBe(false);

        _question = false;
        Notice("starting");
        _cursor.State.ShouldBe(true);
    }

    [Fact]
    public void A_question_that_sends_the_curtain_away_shows_the_mouse()
    {
        Connect();
        _env.Focus(_playnite);
        _covers = false;
        _question = true;

        _service.Tick();

        _cursor.State.ShouldBe(false);
    }

    [Fact]
    public void B_keeps_the_mouse_hidden()
    {
        AskAboutSteam();
        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.B);

        _cursor.State.ShouldBe(true);
    }

    [Fact]
    public void The_end_of_the_stream_takes_the_retracted_label_away()
    {
        AskAboutSteam();
        _service.Buttons(GamepadButtons.None);
        _service.Buttons(GamepadButtons.A);

        _service.StreamEnded();

        _screen[^1].ShouldBe("no-retracted");
    }

    [Fact]
    public void A_game_that_ends_logs_its_store_and_the_launcher_windows_that_got_in_front()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        ProcessIdentity steam = _env.Start(300, "steam", _start);
        _env.Focus(steam);
        _service.Tick();
        _service.Tick();
        _env.Focus(_playnite);
        _service.Tick();
        _env.Focus(steam);
        _service.Tick();

        Notice("stopped");

        LauncherLines().ShouldBe(["game from 'Steam'; launcher window in front: Steam x2"]);
    }

    [Theory]
    [InlineData("cancelled")]
    [InlineData("stopped")]
    public void A_game_with_no_launcher_window_logs_none(string end)
    {
        StreamingWithoutCurtain();
        Notice("starting");

        Notice(end);
        _service.StreamEnded();

        LauncherLines().ShouldBe(["game from 'Steam'; launcher window in front: none"]);
    }

    [Fact]
    public void A_stream_that_ends_with_the_game_open_still_logs_it()
    {
        StreamingWithoutCurtain();
        Notice("starting");

        _service.StreamEnded();

        LauncherLines().Count.ShouldBe(1);
    }

    [Fact]
    public void With_the_curtain_off_the_launcher_window_is_not_watched()
    {
        Connect(new() { Show = false });
        Notice("starting");

        Notice("stopped");

        LauncherLines().ShouldBe(["game from 'Steam'; launcher window in front: not watched"]);
    }
}

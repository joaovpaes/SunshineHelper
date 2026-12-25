using Shouldly;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>The curtain of a game that is closing or stopped: it stays until Playnite is really in front.</summary>
public sealed class CurtainCloseGameTests : CurtainServiceTest
{
    [Fact]
    public void A_game_that_ends_with_Playnite_already_in_front_needs_no_curtain()
    {
        StreamingWithoutCurtain();
        _env.Focus(_playnite);

        Notice("stopped");

        _screen.ShouldBeEmpty();
    }

    [Fact]
    public void A_game_that_ends_by_itself_is_covered()
    {
        StreamingWithoutCurtain();
        _env.Focus(_game);

        Notice("stopped");

        _view!.Kind.ShouldBe(CurtainKind.GameEnded);
    }

    [Fact]
    public void Closing_a_game_brings_Playnite_and_leaves_when_it_is_in_front()
    {
        StreamingWithoutCurtain();
        _env.Focus(_game);

        _service.CloseStarted("Delta");
        _view!.Kind.ShouldBe(CurtainKind.Close);
        _service.CloseSettled(true);

        _env.Calls.ShouldContain("front:Playnite.FullscreenApp");
        _env.Focus(_playnite);
        _service.Tick();
        _service.Tick();
        _screen[^1].ShouldBe("hide");
    }

    [Fact]
    public void Closing_a_game_Playnite_started_waits_for_its_running_screen_to_go()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _service.CloseStarted("Delta");
        _service.CloseSettled(true);
        _env.Focus(_playnite);

        _service.Tick();
        _service.Tick();
        _service.IsActive.ShouldBeTrue("Playnite still shows the game running");

        Notice("stopped");
        _service.Tick();
        _service.Tick();
        _service.IsActive.ShouldBeTrue("the screen is still fading out");

        _time.Now += CurtainService.RunningScreenFade;
        _service.Tick();
        _service.Tick();

        _screen[^1].ShouldBe("hide");
        _view!.Kind.ShouldBe(CurtainKind.Close);
    }

    [Fact]
    public void Closing_a_game_after_resuming_the_stream_still_waits_for_the_running_screen_to_go()
    {
        // D-CORTINA-FECHAR-APOS-RETOMADA: Playnite said "starting" in the stream before the pause.
        StreamingWithoutCurtain();
        Notice("starting");
        _signal.Open = true;
        _service.StreamEnded();
        StreamingWithoutCurtain();

        _service.CloseStarted("Delta");
        _service.CloseSettled(true);
        _env.Focus(_playnite);
        _service.Tick();
        _service.Tick();
        _service.IsActive.ShouldBeTrue("Playnite still shows the game running");

        Notice("stopped");
        _time.Now += CurtainService.RunningScreenFade;
        _service.Tick();
        _service.Tick();

        _screen[^1].ShouldBe("hide");
        _log.Entries.ShouldContain(entry => entry.Message == "the stream starts with a game open in Playnite");
    }

    [Fact]
    public void A_start_said_by_a_Playnite_that_is_gone_does_not_hold_the_next_stream()
    {
        // No stream was on, and that Playnite closed without saying the game stopped.
        Notice("starting");
        StreamingWithoutCurtain();

        _service.CloseStarted("Delta");
        _service.CloseSettled(true);
        _env.Focus(_playnite);
        _service.Tick();
        _service.Tick();

        _screen[^1].ShouldBe("hide");
    }

    [Fact]
    public void A_game_that_stays_open_is_not_left_covered()
    {
        StreamingWithoutCurtain();
        _service.CloseStarted("Delta");

        _service.CloseSettled(false);

        _screen.ShouldBe(["show", "hide"]);
    }

    [Fact]
    public void A_game_still_closing_after_the_wait_stays_covered_up_to_the_limit()
    {
        StreamingWithoutCurtain();
        _env.Focus(_game);
        _service.CloseStarted("Delta");

        _time.Now += TimeSpan.FromSeconds(5);
        _service.CloseSettled(false, stillClosing: true);
        _time.Now += TimeSpan.FromSeconds(30);
        _service.Tick();

        _screen.ShouldBe(["show", "update"], "the way out, after 15 s");

        _time.Now += TimeSpan.FromSeconds(10);
        _service.Tick();

        _screen[^1].ShouldBe("hide");
    }

    // CE1: the app ends the game 45 s after its window went, which can be later than the limit of the request.
    [Fact]
    public void A_stuck_game_stays_covered_until_the_app_ends_it()
    {
        StreamingWithoutCurtain();
        _env.Focus(_game);
        _service.CloseStarted("Delta");
        _live.CloseRequested(_game, _time.Now);
        _time.Now += TimeSpan.FromSeconds(5);
        _service.CloseSettled(false, stillClosing: true);
        _live.GameLeaving(_game, _time.Now);

        _time.Now += TimeSpan.FromSeconds(45);
        _service.Tick();
        _screen.ShouldBe(["show", "update"], "the way out, after 15 s");

        // Its window is back: the usual limit, already over, counts again.
        _live.GameLeaving(_game, goneAt: null);
        _service.Tick();
        _screen[^1].ShouldBe("hide");
    }

    [Fact]
    public void A_window_the_closed_game_left_in_front_gives_way_to_Playnite_and_the_curtain_leaves_without_a_notice()
    {
        // D-CORTINA-JANELA-NA-FRENTE (2026-12-21): the game crashed while closing, and its error report stayed in front.
        // That program lives in the game's folder, so Playnite never says the game stopped.
        ClosingAGameFromPlaynite();
        _time.Now += TimeSpan.FromSeconds(5);
        _service.CloseSettled(false, stillClosing: true);
        ProcessIdentity report = _env.Start(300, "CrashReportClient", _start);
        _env.Focus(report);
        _time.Now += TimeSpan.FromSeconds(8);
        _service.Tick();
        AskedForPlaynite().ShouldBe(0, "the game is still closing");

        _service.CloseSettled(true);
        AskedForPlaynite().ShouldBe(1);
        TickFor(TimeSpan.FromSeconds(2));
        AskedForPlaynite().ShouldBe(3, "Windows refused, so it is asked again every second");

        _env.Focus(_playnite);
        TickFor(TimeSpan.FromSeconds(5));
        _service.IsActive.ShouldBeTrue("Playnite says the game stopped some seconds after it left");
        AskedForPlaynite().ShouldBe(3, "it is in front already");

        TickFor(TimeSpan.FromSeconds(2));
        _screen.ShouldBe(["show", "update", "hide"], "the way out, after 15 s");
        _env.Running.ShouldContain(report, "nothing is closed");
        _minimized.ShouldBe(0);
        _log.Entries.Count(entry => entry.Message == "asked Playnite to the front again; in front: CrashReportClient").ShouldBe(1);
        _log.Entries.ShouldContain(entry => entry.Message == "left: Playnite is in front but never said the game stopped");
    }

    [Fact]
    public void The_slowest_stopped_notice_is_still_waited_for_with_its_fade()
    {
        ClosingAGameFromPlaynite();
        _service.CloseSettled(true);
        _env.Focus(_playnite);
        TickFor(TimeSpan.FromSeconds(7.25));

        Notice("stopped");
        TickFor(TimeSpan.FromSeconds(1.25));
        _service.IsActive.ShouldBeTrue("its running screen is still fading out");

        TickFor(TimeSpan.FromSeconds(0.5));
        _screen.ShouldBe(["show", "hide"]);
        _log.Entries.ShouldContain(entry => entry.Message == "left: the target is in front");
    }

    [Fact]
    public void A_window_that_never_gives_way_is_uncovered_at_the_limit_counted_from_when_the_game_left()
    {
        ClosingAGameFromPlaynite();
        _time.Now += TimeSpan.FromSeconds(5);
        _service.CloseSettled(false, stillClosing: true);
        _env.Focus(_env.Start(300, "CrashReportClient", _start));
        _service.CloseSettled(true);

        TickFor(CurtainTimings.Default.BackToPlaynite - CurtainService.ReadInterval);
        _screen.ShouldBe(["show", "update"], "the way out, after 15 s");
        TickFor(CurtainService.ReadInterval);

        _screen.ShouldBe(["show", "update", "timeout", "hide"]);
    }

    [Fact]
    public void The_overlay_opened_over_the_closing_curtain_keeps_the_focus()
    {
        ClosingAGameFromPlaynite();
        _service.CloseSettled(true);
        _env.Focus(_env.Start(Environment.ProcessId, "SunshineHelper", _start));

        TickFor(TimeSpan.FromSeconds(3));

        AskedForPlaynite().ShouldBe(1);
    }

    [Fact]
    public void Without_Playnite_there_is_nothing_to_ask_nor_to_write()
    {
        ClosingAGameFromPlaynite();
        _env.Running.Remove(_playnite);
        _env.Focus(_env.Start(300, "CrashReportClient", _start));
        _service.CloseSettled(true);

        TickFor(TimeSpan.FromSeconds(3));

        AskedForPlaynite().ShouldBe(0);
        _log.Entries.ShouldNotContain(entry => entry.Message.StartsWith("asked Playnite", StringComparison.Ordinal));
    }

    [Fact]
    public void A_request_for_the_front_that_is_still_running_is_not_doubled()
    {
        // A store in front is answered at every reading, and a request Windows refuses takes longer than that.
        var running = new TaskCompletionSource<bool>();
        ClosingAGameFromPlaynite();
        _focusing = running.Task;
        _env.Focus(_env.Start(300, "steam", _start));

        TickFor(TimeSpan.FromSeconds(1));
        AskedForPlaynite().ShouldBe(1);

        running.SetResult(false);
        TickFor(CurtainService.ReadInterval);
        AskedForPlaynite().ShouldBe(2);
    }

    /// <summary>A game Playnite started is in front, and the person asked to close it.</summary>
    private void ClosingAGameFromPlaynite()
    {
        GameInFrontAfterStart();
        _screen.Clear();
        _env.Calls.Clear();
        _service.CloseStarted("Delta");
    }

    private int AskedForPlaynite() => _env.Calls.Count(call => call == "front:Playnite.FullscreenApp");

    /// <summary>Reads the window in front like the app does, for <paramref name="time"/>.</summary>
    private void TickFor(TimeSpan time)
    {
        for (TimeSpan passed = TimeSpan.Zero; passed < time; passed += CurtainService.ReadInterval)
        {
            _time.Now += CurtainService.ReadInterval;
            _service.Tick();
        }
    }
}

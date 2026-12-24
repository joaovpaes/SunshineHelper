using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>REF8: what each notice of Playnite does to the curtain and to what it knows of the game.</summary>
public sealed class CurtainNoticeTests : CurtainServiceTest
{
    [Fact]
    public void A_notice_is_good_up_to_its_age_limit()
    {
        StreamingWithoutCurtain();

        Notice("starting", _time.Now - CurtainService.NoticeMaxAge);

        _screen.ShouldBe(["show"]);
    }

    [Fact]
    public void A_new_start_with_the_last_game_still_in_front_is_covered()
    {
        GameInFrontAfterStart();
        _time.Now += TimeSpan.FromSeconds(1);

        Notice("starting");

        _view!.Kind.ShouldBe(CurtainKind.Launch);
        _screen[^1].ShouldBe("show");
        _watches[^1].ShouldBe("stop");
    }

    [Fact]
    public void A_stopped_notice_is_ignored_only_with_the_watched_game_in_front()
    {
        GameInFrontAfterStart();
        Notice("stopped");
        _log.Lines(DiagnosticEvents.CurtainNotice)[^1].ShouldBe("stopped ignored: the game is still in front");
        _watches.ShouldBe(["watch:Charlie:2000"]);

        _env.Focus(_playnite);
        _time.Now += TimeSpan.FromSeconds(1);
        Notice("stopped");

        _log.Lines(DiagnosticEvents.CurtainNotice)[^1].ShouldBe("notice: Stopped");
        _watches.ShouldBe(["watch:Charlie:2000", "stop"]);
    }

    [Fact]
    public void Each_game_has_its_own_line_about_the_launchers()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_env.Start(300, "steam", _start));
        _service.Tick();

        Notice("starting", name: "Echo", source: "");
        LauncherLines().ShouldBe(["game from 'Steam'; launcher window in front: Steam x1"], "the first game never said how it ended");

        _service.Tick();
        Notice("cancelled");
        LauncherLines()[^1].ShouldBe("game from 'unknown'; launcher window in front: Steam x1");
    }

    [Fact]
    public void A_cancelled_start_keeps_the_card_of_the_game()
    {
        StreamingWithoutCurtain();
        _found = new(CurtainCoverSource.Playnite, "copy.jpg");
        Notice("starting");

        Notice("cancelled");

        _view!.Kind.ShouldBe(CurtainKind.BackToPlaynite);
        _view.Game.ShouldBe("Delta");
        _view.Source.ShouldBe("Steam");
        _view.Cover.ShouldBe(_found);
    }

    [Fact]
    public void A_start_without_a_source_or_a_folder_waits_for_no_folder()
    {
        StreamingWithoutCurtain();
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));

        Notice("starting", source: "", folder: "");
        _view!.Source.ShouldBeNull();

        _env.Focus(_game);
        TickTwice();
        _service.IsActive.ShouldBeTrue("nothing says which program is the game");
    }

    [Fact]
    public void A_stopped_notice_without_a_start_still_names_the_game()
    {
        StreamingWithoutCurtain();
        _env.Focus(_game);

        Notice("stopped");

        _view!.Kind.ShouldBe(CurtainKind.GameEnded);
        _view.Game.ShouldBe("Delta");
        _asked.ShouldBe(["Delta||0"]);
        LauncherLines().ShouldBe(["game from 'Steam'; launcher window in front: not watched"]);
    }

    [Fact]
    public void A_game_that_ends_under_the_curtain_of_its_start_changes_the_text()
    {
        StreamingWithoutCurtain();
        Notice("starting");

        Notice("stopped");

        _screen.ShouldBe(["show", "update"]);
        _view!.Kind.ShouldBe(CurtainKind.GameEnded);
        _log.Lines(DiagnosticEvents.CurtainShown)[^1].ShouldBe("now GameEnded");
    }

    [Fact]
    public void A_new_start_counts_the_time_of_a_window_that_does_not_fill_the_screen_again()
    {
        StreamingWithoutCurtain();
        _covers = false;
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));
        _env.Focus(_game);
        Notice("starting");
        _service.Tick();
        _time.Now += TimeSpan.FromSeconds(3);

        Notice("starting");
        _service.Tick();
        _time.Now += TimeSpan.FromSeconds(3);
        TickTwice();
        _service.IsActive.ShouldBeTrue("6 s in all, but 3 s of this start");

        _time.Now += TimeSpan.FromSeconds(2);
        TickTwice();
        _service.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void Every_Playnite_notice_leaves_a_line_saying_what_was_done_with_it()
    {
        _notice = null;
        _service.NoticeChanged();
        _notice = "{ broken";
        _service.NoticeChanged();
        Notice("starting", _time.Now - TimeSpan.FromSeconds(30));
        Notice("cancelled");
        StreamingWithoutCurtain();
        Notice("starting");
        _service.NoticeChanged(); // the watcher fires more than once for one write

        NoticeLines().ShouldBe(
        [
            "notice ignored: the file could not be read",
            "notice ignored: not understood",
            "notice ignored: Starting is 30 s old",
            "notice: Cancelled (no stream)",
            "notice: Starting",
        ]);
    }

    [Fact]
    public void A_notice_with_the_curtain_off_says_so()
    {
        Connect(new() { Show = false });

        Notice("starting");

        NoticeLines().ShouldBe(["notice: Starting (curtain off)"]);
    }
}

using Shouldly;
using SunshineHelper.Application.Pause;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>The curtain of a game that starts: which window counts as the game, and a start that did not happen.</summary>
public sealed class CurtainGameStartTests : CurtainServiceTest
{
    [Fact]
    public void A_game_start_waits_for_the_window_of_the_install_folder()
    {
        StreamingWithoutCurtain();
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));

        Notice("starting");

        _view!.Kind.ShouldBe(CurtainKind.Launch);
        _view.Game.ShouldBe("Delta");
        _view.Source.ShouldBe("Steam");

        _service.Tick();
        _service.IsActive.ShouldBeTrue("Playnite is still in front");

        _env.Focus(_game);
        _service.Tick();
        _service.Tick();

        _screen[^1].ShouldBe("hide");
    }

    [Fact]
    public void A_launcher_window_never_counts_as_the_game()
    {
        StreamingWithoutCurtain();
        ProcessIdentity launcher = _env.Start(300, "gamingservicesui", _start);
        _fakes.Search.InFolder.Add(new FoundProcess(launcher, 1, Elevated: false));
        Notice("starting");

        _env.Focus(launcher);
        _service.Tick();
        _service.Tick();

        _service.IsActive.ShouldBeTrue("a launcher is not the game");
    }

    [Fact]
    public void A_game_in_a_window_counts_only_after_staying_in_front()
    {
        StreamingWithoutCurtain();
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));
        Notice("starting");
        _env.Focus(_game);
        _covers = false;

        _service.Tick();
        _time.Now += TimeSpan.FromSeconds(4);
        _service.Tick();
        _service.IsActive.ShouldBeTrue("many games open in a window just before going full screen");

        _time.Now += TimeSpan.FromSeconds(1);
        _service.Tick();
        _service.Tick();

        _screen[^1].ShouldBe("hide");
    }

    [Fact]
    public void A_cancelled_start_goes_back_to_Playnite()
    {
        StreamingWithoutCurtain();
        Notice("starting");

        Notice("cancelled");

        _view!.Kind.ShouldBe(CurtainKind.BackToPlaynite);
        _env.Calls.ShouldContain("front:Playnite.FullscreenApp");
    }

    [Theory]
    [InlineData(-11)]
    [InlineData(-60)]
    public void An_old_notice_is_ignored(int seconds)
    {
        StreamingWithoutCurtain();

        Notice("starting", _start.AddSeconds(seconds));

        _screen.ShouldBeEmpty();
    }

    [Fact]
    public void Without_a_stream_a_notice_or_a_close_shows_nothing()
    {
        Notice("starting");
        _service.CloseStarted("Delta");

        _screen.ShouldBeEmpty();
    }
}

using Shouldly;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>REF8: whose card the curtain draws, and when it looks for another picture.</summary>
public sealed class CurtainCardTests : CurtainServiceTest
{
    private static readonly CurtainCover _fromPlaynite = new(CurtainCoverSource.Playnite, "copy.jpg");

    [Fact]
    public void Another_game_takes_the_place_of_the_one_on_the_card_without_its_picture()
    {
        StreamingWithoutCurtain();
        Notice("starting", cover: "cover.png");

        _service.CloseStarted("Echo");

        _view!.Game.ShouldBe("Echo");
        _asked.ShouldBe(["Delta|cover.png|0", "Echo||0"]);
    }

    [Fact]
    public void A_game_without_a_name_gets_the_drawn_card()
    {
        StreamingWithoutCurtain();
        _found = _fromPlaynite;
        Notice("starting");

        _service.CloseStarted(null);

        _view!.Game.ShouldBeNull();
        _view.Cover.ShouldBe(CurtainCover.Generated);
    }

    [Fact]
    public void A_start_during_the_connection_chooses_the_card_even_for_the_last_game()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _service.StreamEnded();
        _time.Now += TimeSpan.FromSeconds(1);
        Connect();

        Notice("starting");

        _asked.Count.ShouldBe(2);
    }

    [Fact]
    public void The_icon_is_kept_only_for_a_game_without_a_picture()
    {
        _found = _fromPlaynite;

        GameInFrontAfterStart();

        _kept.ShouldBeEmpty();
    }

    [Fact]
    public void The_icon_of_a_store_or_of_Playnite_is_never_kept()
    {
        StreamingWithoutCurtain();
        Notice("starting");
        _env.Focus(_env.Start(300, "steam", _start));
        _service.Tick();

        _service.CloseStarted("Delta");
        Notice("stopped");
        _time.Now += CurtainService.RunningScreenFade;
        _env.Focus(_playnite);
        TickTwice();

        _service.IsActive.ShouldBeFalse();
        _kept.ShouldBeEmpty();
    }
}

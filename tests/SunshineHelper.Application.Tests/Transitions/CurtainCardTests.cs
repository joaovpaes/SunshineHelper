using Shouldly;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.Application.Tests.Transitions;

/// <summary>What the curtain draws: whose card, and when it looks for another picture.</summary>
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

    // D-CORTINA-SEM-CAPA-RETOMADA: the app may even have been closed since that game started.
    [Fact]
    public void After_resuming_the_curtain_of_the_game_that_ends_shows_its_picture()
    {
        _found = _fromPlaynite;
        ResumeWithTheGameInFront(new("Delta", 200, @"C:\Games\Delta", _start, "Steam", "cover.png"));

        _env.Focus(_playnite);
        _service.GameWindowGone();

        _view!.Kind.ShouldBe(CurtainKind.GameEnded);
        _view.Game.ShouldBe("Delta");
        _view.Source.ShouldBe("Steam");
        _view.Cover.ShouldBe(_fromPlaynite);
        _asked.ShouldBe(["Delta|cover.png|0"]);
    }

    [Fact]
    public void After_resuming_a_record_that_cannot_be_read_leaves_the_game_without_a_name()
    {
        ResumeWithTheGameInFront(game: null);

        _env.Focus(_playnite);
        _service.GameWindowGone();

        _view!.Kind.ShouldBe(CurtainKind.GameEnded);
        _view.Game.ShouldBeNull();
        _view.Cover.ShouldBe(CurtainCover.Generated);
    }

    [Fact]
    public void The_curtain_of_the_connection_stays_about_the_device_with_a_game_open()
    {
        _found = _fromPlaynite;
        ResumeWithTheGameInFront(new("Delta", 200, @"C:\Games\Delta", _start, "Steam", "cover.png"));

        _view!.Kind.ShouldBe(CurtainKind.Connect);
        _view.Cover.ShouldBeNull();
        _asked.ShouldBeEmpty();
    }

    private void ResumeWithTheGameInFront(PlayniteGameRecord? game)
    {
        _signal.Open = true;
        _signal.Game = game;
        _fakes.Record(@"C:\Games\Delta");
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));
        Connect();
        _service.StreamApplied(true);
        _env.Focus(_game);
        TickTwice();
        _service.IsActive.ShouldBeFalse();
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

    [Fact]
    public void The_connection_curtain_carries_the_card_of_the_profile()
    {
        Connect(new() { IconId = "laptop", ColorId = 3 });

        _view!.Card.ShouldBe(new CurtainCard("laptop", 3, null));
    }

    [Theory]
    [InlineData("mine.jpg", @"C:\cards\mine.jpg")]
    [InlineData("gone.jpg", null)]
    public void An_image_card_carries_the_picture_when_it_is_there(string file, string? path)
    {
        Connect(new() { Kind = CurtainCardKind.Image, ImageFile = file });

        _view!.Card!.ImagePath.ShouldBe(path);
    }

    [Fact]
    public void A_game_curtain_has_no_device_card()
    {
        StreamingWithoutCurtain();

        Notice("starting");

        _view!.Card.ShouldBeNull();
    }

    [Fact]
    public void A_game_card_takes_the_cover_Playnite_sent_and_keeps_it_when_closing()
    {
        StreamingWithoutCurtain();
        _found = new(CurtainCoverSource.Playnite, "copy.jpg");

        Notice("starting", cover: "cover.png");

        _view!.Cover.ShouldBe(_found);
        _asked.ShouldBe(["Delta|cover.png|0"]);

        _found = CurtainCover.Generated;
        _service.CloseStarted("Delta", "Charlie");

        _asked.Count.ShouldBe(1, "a curtain that is up never swaps the card of the same game");
        _view.Cover!.Source.ShouldBe(CurtainCoverSource.Playnite);

        _service.CloseSettled(false);
        _service.CloseStarted("Delta", "Charlie");

        _asked[^1].ShouldBe("Delta|cover.png|200");
        _log.Entries.ShouldContain(entry => entry.Message == "capa: playnite");
        _log.Entries.ShouldNotContain(entry => entry.Message.Contains("cover.png", StringComparison.Ordinal));
    }

    [Fact]
    public void The_icon_of_a_game_without_a_cover_is_kept_when_it_comes_to_the_front()
    {
        StreamingWithoutCurtain();
        _fakes.Search.InFolder.Add(new FoundProcess(_game, 1, Elevated: false));
        Notice("starting");
        _env.Focus(_game);

        _service.Tick();

        _kept.ShouldBe(["Delta|200"]);
    }

    [Fact]
    public void The_connection_card_is_the_device_and_asks_for_no_cover()
    {
        Connect();

        _view!.Cover.ShouldBeNull();
        _asked.ShouldBeEmpty();
    }
}

using Shouldly;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Domain.Tests.Session;

/// <summary>REF9a (ADR 0069): how long each fact about the stream and its game is known.</summary>
public class LiveSessionRuleTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 23, 20, 0, 0, TimeSpan.Zero);

    /// <summary>A stream with its profile applied and a game Playnite started in it.</summary>
    private static LiveSession Playing() => Starting(LiveSessionRule.ProfileApplied(Connected()));

    private static LiveSession Connected(bool curtain = true) => LiveSessionRule.StreamStarting(LiveSession.Empty, "Tablet", "Sofá", curtain);

    private static LiveSession Starting(LiveSession session, string name = "Delta", string source = "Steam", string folder = @"C:\Games\Delta", string cover = "delta.png") =>
        LiveSessionRule.GameStarting(session, name, source, folder, cover);

    [Fact]
    public void Before_the_first_stream_nothing_is_known()
    {
        LiveSession.Empty.Stream.ShouldBeNull();
        LiveSession.Empty.Game.ShouldBe(new LiveGameFacts());
        LiveSession.Empty.Game.FollowedByPlaynite.ShouldBeNull("nobody asked is not the same as no");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_stream_starts_with_its_device_and_a_profile_not_applied_yet(bool curtain)
    {
        Connected(curtain).Stream.ShouldBe(new LiveStreamFacts("Tablet", "Sofá", curtain, Applied: false));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_profile_is_applied_to_the_stream_in_progress(bool curtain)
    {
        LiveSessionRule.ProfileApplied(Connected(curtain)).Stream.ShouldBe(new LiveStreamFacts("Tablet", "Sofá", curtain, Applied: true));
    }

    [Fact]
    public void Without_a_stream_there_is_no_profile_to_apply()
    {
        LiveSessionRule.ProfileApplied(LiveSession.Empty).ShouldBe(LiveSession.Empty);
    }

    [Fact]
    public void Each_stream_waits_for_its_own_profile()
    {
        LiveSession again = LiveSessionRule.StreamStarting(Playing(), "Phone", "Travel", curtain: false);

        again.Stream.ShouldBe(new LiveStreamFacts("Phone", "Travel", Curtain: false, Applied: false));
    }

    [Fact]
    public void The_start_Playnite_tells_says_everything_about_the_game()
    {
        Playing().Game.ShouldBe(new LiveGameFacts
        {
            Name = "Delta",
            Source = "Steam",
            Folder = @"C:\Games\Delta",
            Cover = new LiveGameCover("Delta", "delta.png"),
            FollowedByPlaynite = true,
        });
    }

    [Fact]
    public void What_Playnite_leaves_empty_is_unknown()
    {
        LiveGameFacts game = Starting(Connected(), source: "", folder: "", cover: "").Game;

        game.Name.ShouldBe("Delta");
        game.Source.ShouldBeNull();
        game.Folder.ShouldBeNull();
        game.Cover.ShouldBeNull();
    }

    [Fact]
    public void Another_start_leaves_nothing_of_the_game_before()
    {
        LiveGameFacts game = Starting(Playing(), "Echo", source: "", folder: "", cover: "").Game;

        game.ShouldBe(new LiveGameFacts { Name = "Echo", FollowedByPlaynite = true });
    }

    [Fact]
    public void Without_a_stream_a_start_says_only_that_Playnite_follows_a_game()
    {
        Starting(LiveSession.Empty).ShouldBe(LiveSession.Empty with { Game = new LiveGameFacts { FollowedByPlaynite = true } });
    }

    [Fact]
    public void A_cancelled_start_keeps_the_game_that_was_about_to_open()
    {
        LiveSession before = Playing();

        LiveSessionRule.StartCancelled(before).ShouldBe(before with { Game = before.Game with { FollowedByPlaynite = false } });
    }

    [Fact]
    public void A_game_that_stopped_is_still_the_one_on_the_card()
    {
        LiveSession before = Playing();

        LiveSessionRule.GameStopped(before, _now)
            .ShouldBe(before with { Game = before.Game with { FollowedByPlaynite = false, StoppedAt = _now } });
    }

    [Fact]
    public void The_hour_a_game_stopped_outlives_the_next_start_and_the_stream()
    {
        LiveSession stopped = LiveSessionRule.GameStopped(Playing(), _now);

        Starting(stopped, "Echo").Game.StoppedAt.ShouldBe(_now);
        LiveSessionRule.StreamEnded(stopped).Game.StoppedAt.ShouldBe(_now);
        LiveSessionRule.StreamStarting(stopped, "Tablet", "Sofá", curtain: true).Game.StoppedAt.ShouldBe(_now);
    }

    [Fact]
    public void The_end_of_the_stream_ends_what_was_known_of_it()
    {
        LiveSession before = Playing();

        LiveSessionRule.StreamEnded(before)
            .ShouldBe(before with { Stream = null, Game = before.Game with { FollowedByPlaynite = null } });
    }

    // D-CORTINA-SEM-CAPA-RETOMADA: only Playnite's file knows whether that game is still the one open.
    [Theory]
    [InlineData("Delta", "Steam", @"C:\Games\Delta", "delta.png")]
    [InlineData("Echo", "EA", @"C:\Games\Echo", "echo.png")]
    public void The_game_Playnites_file_names_is_the_one_of_the_stream_that_comes_back(string name, string source, string folder, string cover)
    {
        LiveSession back = LiveSessionRule.PlayniteAnswered(
            LiveSessionRule.StreamStarting(LiveSessionRule.StreamEnded(Playing()), "Tablet", "Sofá", curtain: true), gameOpen: true);

        LiveSessionRule.GameStillOpen(back, name, source, folder, cover).ShouldBe(back with
        {
            Game = new LiveGameFacts { Name = name, Source = source, Folder = folder, Cover = new LiveGameCover(name, cover), FollowedByPlaynite = true },
        });
    }

    [Fact]
    public void What_Playnites_file_does_not_say_about_the_open_game_is_unknown()
    {
        LiveGameFacts game = LiveSessionRule.GameStillOpen(Playing(), "Echo", string.Empty, string.Empty, string.Empty).Game;

        (game.Name, game.Source, game.Folder, game.Cover).ShouldBe(("Echo", null, null, null));
    }

    [Fact]
    public void A_stream_that_comes_back_knows_the_folder_and_the_picture_but_not_the_name()
    {
        LiveSession back = LiveSessionRule.StreamStarting(LiveSessionRule.StreamEnded(Playing()), "Tablet", "Sofá", curtain: true);

        back.Game.ShouldBe(new LiveGameFacts { Folder = @"C:\Games\Delta", Cover = new LiveGameCover("Delta", "delta.png") });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Each_stream_asks_again_whether_Playnite_follows_a_game(bool before)
    {
        LiveSession known = LiveSessionRule.PlayniteAnswered(LiveSession.Empty, before);

        LiveSessionRule.StreamStarting(known, "Tablet", "Sofá", curtain: true).Game.FollowedByPlaynite.ShouldBeNull();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void What_Playnites_file_answers_takes_the_place_of_not_knowing(bool open)
    {
        LiveSession before = Connected();

        LiveSessionRule.PlayniteAnswered(before, open)
            .ShouldBe(before with { Game = before.Game with { FollowedByPlaynite = open } });
    }

    [Theory]
    [InlineData("Echo")]
    [InlineData(null)]
    public void The_game_named_by_who_closes_it_keeps_the_rest_Playnite_told(string? name)
    {
        LiveSession before = Playing();

        LiveSessionRule.GameNamed(before, name).ShouldBe(before with { Game = before.Game with { Name = name } });
    }

    [Fact]
    public void A_new_fact_never_changes_the_record_somebody_is_reading()
    {
        LiveSession read = Playing();

        LiveSessionRule.StreamEnded(LiveSessionRule.GameStopped(read, _now));

        read.ShouldBe(Playing());
    }
}

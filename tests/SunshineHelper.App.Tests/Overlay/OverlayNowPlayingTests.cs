using Shouldly;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.App.Tests.Overlay;

/// <summary>The card of the open game on the home screen (E27a).</summary>
public sealed class OverlayNowPlayingTests : OverlayHostTest
{
    private static readonly OverlayGame _game = new("Ashen Keep", "Steam", null);

    [Fact]
    public void The_card_has_the_game_and_for_how_long_the_stream_has_been_on()
    {
        Start();
        Services.Now = _game;
        Host.Open();
        Step();

        // The test's session began 30 minutes before the overlay opened.
        OverlayNowPlaying card = Surface.View!.NowPlaying.ShouldNotBeNull();
        card.Game.ShouldBe(_game);
        card.Streaming.ShouldNotBeNull().TotalMinutes.ShouldBe(30, 0.1);
    }

    [Fact]
    public void Without_a_game_the_card_still_says_for_how_long()
    {
        Start();
        Host.Open();
        Step();

        OverlayNowPlaying card = Surface.View!.NowPlaying.ShouldNotBeNull();
        card.Game.ShouldBeNull();
        card.Streaming.ShouldNotBeNull();
    }

    [Theory]
    [InlineData(false, """{"schemaVersion":2,"name":"Ashen Keep"}""")]
    [InlineData(true, "not json")]
    [InlineData(true, null)]
    public async Task No_game_when_the_file_is_left_over_or_unreadable(bool open, string? json)
    {
        var reader = new NowPlayingReader(new Playnite(open, json), new Covers(), () => null);

        (await reader.ReadAsync()).ShouldBeNull();
    }

    [Fact]
    public async Task No_game_when_the_running_programs_cannot_be_looked_at()
    {
        var playnite = new Playnite(true, """{"schemaVersion":2,"name":"Ashen Keep"}""") { Failure = new InvalidOperationException("the program closed meanwhile") };
        var reader = new NowPlayingReader(playnite, new Covers(), () => null);

        (await reader.ReadAsync()).ShouldBeNull();
    }

    [Fact]
    public async Task The_picture_is_asked_again_until_there_is_one()
    {
        var covers = new Covers();
        var reader = new NowPlayingReader(new Playnite(true, """{"schemaVersion":2,"name":"Ashen Keep","source":"Steam"}"""), covers, () => 42);

        (await reader.ReadAsync()).ShouldBe(_game);
        covers.Picture = "capa.jpg";
        (await reader.ReadAsync()).ShouldBe(_game with { ImagePath = "capa.jpg" });
        (await reader.ReadAsync()).ShouldBe(_game with { ImagePath = "capa.jpg" });

        covers.Asked.ShouldBe(2);
        covers.ProcessId.ShouldBe(42);
    }

    private sealed class Playnite(bool open, string? json) : IPlayniteGameReader
    {
        public Exception? Failure { get; init; }

        public bool GameIsOpen() => Failure is null ? open : throw Failure;

        public PlayniteGameRecord? GameThatMayBeOpen() => PlayniteGameRecord.TryParse(json);

        public IDisposable Watch(Action changed) => throw new NotSupportedException();
    }

    private sealed class Covers : ICurtainCovers
    {
        public string? Picture { get; set; }

        public int Asked { get; private set; }

        public int ProcessId { get; private set; }

        public CurtainCover Pick(string game, string coverPath, int processId)
        {
            Asked++;
            ProcessId = processId;
            return Picture is null ? CurtainCover.Generated : new(CurtainCoverSource.Playnite, Picture);
        }

        public string? CardImage(string fileName) => null;

        public void KeepIcon(string game, int processId)
        {
        }
    }
}

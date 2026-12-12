using Shouldly;
using SunshineHelper.Application.Playnite;
using Xunit;

namespace SunshineHelper.Application.Tests.Playnite;

public sealed class PlayniteNoticeTests
{
    [Theory]
    [InlineData("starting", PlayniteNoticeKind.Starting)]
    [InlineData("cancelled", PlayniteNoticeKind.Cancelled)]
    [InlineData("stopped", PlayniteNoticeKind.Stopped)]
    public void Le_cada_aviso_da_extensao(string wire, PlayniteNoticeKind kind)
    {
        var notice = PlayniteNotice.TryParse(
            "{ \"schemaVersion\": 1, \"event\": \"" + wire + "\", \"name\": \"Alpha\", \"installDirectory\": \"D:\\\\A\", \"source\": \"Steam\", \"coverPath\": \"D:\\\\c.png\", \"at\": \"2026-12-11T20:00:00.0000000Z\" }");

        notice.ShouldNotBeNull();
        notice.Kind.ShouldBe(kind);
        notice.Name.ShouldBe("Alpha");
        notice.Source.ShouldBe("Steam");
        notice.CoverPath.ShouldBe("D:\\c.png");
        notice.At.ShouldBe(new DateTimeOffset(2026, 12, 11, 20, 0, 0, TimeSpan.Zero));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("""{ "schemaVersion": 2, "event": "starting", "name": "X" }""")]
    [InlineData("""{ "schemaVersion": 1, "event": "exploded", "name": "X" }""")]
    [InlineData("""{ "schemaVersion": 1, "event": "starting" }""")]
    [InlineData("""{ "schemaVersion": 1, "event": "starting", "name": "  " }""")]
    public void Ignora_o_que_nao_e_um_aviso_conhecido(string? json)
    {
        PlayniteNotice.TryParse(json).ShouldBeNull();
    }

    [Fact]
    public void Arquivo_grande_demais_e_ignorado()
    {
        string json = "{ \"schemaVersion\": 1, \"event\": \"starting\", \"name\": \"X\", \"pad\": \"" + new string('a', PlayniteNotice.MaxBytes) + "\" }";

        PlayniteNotice.TryParse(json).ShouldBeNull();
    }
}

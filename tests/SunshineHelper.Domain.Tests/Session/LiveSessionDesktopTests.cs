using Shouldly;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Domain.Tests.Session;

/// <summary>CE5 (docs/adr/0070-modo-desktop-para-corrigir-erros.md): how long the desktop mode is known to be on.</summary>
public class LiveSessionDesktopTests
{
    private static LiveSession OnTheDesktop() =>
        LiveSessionRule.DesktopOpened(LiveSessionRule.StreamStarting(LiveSession.Empty, "Tablet", "Sofá", curtain: true));

    [Fact]
    public void It_opens_only_in_a_stream()
    {
        OnTheDesktop().Desktop.ShouldBeTrue();
        LiveSessionRule.DesktopOpened(LiveSession.Empty).ShouldBe(LiveSession.Empty);
    }

    [Fact]
    public void Only_leaving_it_a_game_that_starts_and_the_stream_end_it()
    {
        LiveSessionEvents.Where(OnTheDesktop(), known => !known.Desktop)
            .ShouldBe(["stream starting", "stream ended", "game starting", "desktop closed"]);
    }
}

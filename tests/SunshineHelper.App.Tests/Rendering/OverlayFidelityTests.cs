using System.Windows;
using System.Windows.Controls;
using Shouldly;
using SunshineHelper.Application.Overlay;
using Xunit;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>E19e: what the prototype asks of every tab of the overlay (screens 26 to 30).</summary>
[Collection(Sta.Collection)]
public sealed class OverlayFidelityTests
{
    [Fact]
    public void Every_tab_says_the_game_is_frozen_and_Playnite_muted()
    {
        var missing = Sta.Run(() => OverlayLayout.ScreenNames
            .Where(screen => !Texts(OverlayLayout.Open(screen)).Contains("Game frozen") || !Texts(OverlayLayout.Open(screen)).Contains("Playnite muted"))
            .ToList());

        missing.ShouldBeEmpty();
    }

    [Fact]
    public void Close_the_game_names_the_open_game()
    {
        var playing = new OverlayNowPlaying(new OverlayGame("Ashen Keep", "Steam", null), null);

        var texts = Sta.Run(() => Texts(OverlayLayout.Open("Home", playing)));

        texts.Count(t => t == "Ashen Keep").ShouldBe(2); // the card of the game and the row that closes it
    }

    private static List<string> Texts(OverlayWindow window) => [.. Blocks(window.PanelHost).Select(b => b.Text)];

    private static IEnumerable<TextBlock> Blocks(DependencyObject root) =>
        LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>()
            .SelectMany(child => child is TextBlock block ? [block] : Blocks(child));
}

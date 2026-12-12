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

    [Fact]
    public void The_Windows_tab_marks_each_line_and_shows_the_program_file()
    {
        var texts = Sta.Run(() => Texts(OverlayLayout.Open("Windows")));

        texts.ShouldContain("ashen_keep.exe");
        texts.ShouldContain("Frozen");
        texts.ShouldContain("Launcher");
        texts.ShouldContain("Administrator");
        texts.ShouldContain("Opened before");
    }

    private static List<string> Texts(OverlayWindow window) => [.. Blocks(window.PanelHost).Select(b => b.Text)];

    private static IEnumerable<TextBlock> Blocks(DependencyObject root) =>
        LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>()
            .SelectMany(child => child is TextBlock block ? [block] : Blocks(child));
}

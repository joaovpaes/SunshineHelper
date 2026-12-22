using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Domain.Gamepad;
using Xunit;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>
/// PV9 (addendum PV9 of docs/adr/0016-fechar-jogo-pelo-controle.md): the cards at the top right are read on a phone and from
/// the sofa, over whatever Playnite or the game draws there. So nothing shows through them, no text is smaller than the
/// overlay's and nothing runs past their edge, whatever the game's name or the combo.
/// </summary>
[Collection(Sta.Collection)]
public sealed class AlertCardTests
{
    private const string LongName = "The Legend of Heroes: Trails through Daybreak II Ultimate Edition";

    private static readonly Dictionary<string, Action<CloseGameAlertWindow>> _looks = new()
    {
        ["controller"] = w => w.RenderControllerWait(TimeSpan.Zero),
        ["holding"] = w => w.Render(new CloseGameAlertView(CloseGameAlertKind.Holding, LongName, 0.4, Combo: GamepadButtons.Back | GamepadButtons.Y)),
        ["holding, four buttons"] = w => w.Render(new CloseGameAlertView(
            CloseGameAlertKind.Holding, LongName, 0.4, Combo: GamepadButtons.Back | GamepadButtons.LeftShoulder | GamepadButtons.RightShoulder | GamepadButtons.Y)),
        ["working"] = w => w.Render(new CloseGameAlertView(CloseGameAlertKind.Working, LongName)),
        ["cancelled"] = w => w.Render(new CloseGameAlertView(CloseGameAlertKind.Cancelled, LongName)),
        ["did not close"] = w => w.Render(new CloseGameAlertView(CloseGameAlertKind.Result, LongName, Result: CloseGameResult.AwaitingConfirmation, FromOverlay: true)),
        ["ending the session"] = w => w.Render(new CloseGameAlertView(CloseGameAlertKind.EndingSession)),
        ["session goes on"] = w => w.Render(new CloseGameAlertView(CloseGameAlertKind.EndSessionStopped, LongName, EndSession: EndSessionResult.GameNeedsAdministrator)),
    };

    public static TheoryData<string> Looks => [.. _looks.Keys];

    [Theory]
    [MemberData(nameof(Looks))]
    public void Nothing_behind_the_card_shows_through_it(string look)
    {
        byte alpha = Sta.Run(() => ((SolidColorBrush)Card(look).Background).Color.A);
        alpha.ShouldBe(byte.MaxValue);
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void No_text_is_smaller_than_the_overlays(string look)
    {
        // The letter on a controller button ("Y", "LB") and the "+" between them are drawings, not reading text.
        var small = Sta.Run(() => Blocks(Card(look)).Where(b => b.Text.Length > 2 && b.FontSize < VisualRules.OverlayMinimumFont).Select(b => b.Text).ToList());
        small.ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void Nothing_runs_past_the_edge_of_the_card(string look)
    {
        var outside = Sta.Run(() =>
        {
            var card = Card(look);
            double edge = card.ActualWidth - card.Padding.Right + 0.5;
            return Blocks(card)
                .Where(b => b.TransformToAncestor(card).TransformBounds(new Rect(0, 0, b.ActualWidth, b.ActualHeight)).Right > edge)
                .Select(b => b.Text)
                .ToList();
        });
        outside.ShouldBeEmpty();
    }

    private static Border Card(string look)
    {
        Sta.EnsureApplication();
        var window = new CloseGameAlertWindow();
        _looks[look](window);
        var card = (Border)window.Content;
        var size = new Size(4000, 2000);
        card.Measure(size);
        card.Arrange(new Rect(card.DesiredSize));
        card.UpdateLayout();
        return card;
    }

    private static List<TextBlock> Blocks(DependencyObject node)
    {
        var found = new List<TextBlock>();
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            var child = VisualTreeHelper.GetChild(node, i);
            if (child is TextBlock { Text.Length: > 0 } block)
            {
                found.Add(block);
            }

            found.AddRange(Blocks(child));
        }

        return found;
    }
}

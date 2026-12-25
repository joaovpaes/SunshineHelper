using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using Xunit;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>CE5: the question before the desktop mode and the card on the Windows desktop are read on a phone and from the sofa.
/// The card takes the click and never the focus (docs/adr/0070-modo-desktop-para-corrigir-erros.md).</summary>
[Collection(Sta.Collection)]
public sealed class DesktopModeRenderingTests
{
    private const int WmMouseActivate = 0x0021;
    private const int MaNoActivate = 3;

    private static readonly string[] _questionTexts =
    [
        "Confirm.Title", "Confirm.Text", "Confirm.Ok", "Mouse.Title", "Mouse.Xbox", "Mouse.XboxEnd", "Mouse.Others", "Mouse.OthersEnd",
    ];

    public static TheoryData<string, bool> Languages => new() { { "pt-BR", false }, { "pt-BR", true }, { "en", false } };

    [Theory]
    [MemberData(nameof(Languages))]
    public void The_question_says_what_it_is_for_and_how_to_turn_on_the_mouse(string language, bool longer)
    {
        var seen = Sta.Run(() =>
        {
            var window = Ask(language, longer);
            string Text(string key) => (string)System.Windows.Application.Current.FindResource(key);
            return (
                Texts: Blocks(window.ConfirmCard).Select(block => block.Text).ToList(),
                Expected: _questionTexts.Select(end => Text("Overlay.DesktopMode." + end)).ToList(),
                Clipped: VisualRules.ClippedTexts(window.ConfirmCard),
                Height: window.ConfirmCard.ActualHeight,
                HintsHidden: Blocks(window.FooterHost).Count == 0);
        });

        seen.Expected.ShouldBeSubsetOf(seen.Texts);
        seen.Clipped.ShouldBeEmpty();
        seen.Height.ShouldBeInRange(1, 1080);
        seen.HintsHidden.ShouldBeTrue();
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void The_card_hides_what_is_behind_and_everything_on_it_can_be_read(string language, bool longer)
    {
        var seen = Sta.Run(() =>
        {
            var card = Card(language, longer);
            double edge = card.ActualWidth - card.Padding.Right + 0.5;
            return (
                Alpha: ((SolidColorBrush)card.Background).Color.A,
                Small: VisualRules.SmallFonts(card, VisualRules.OverlayMinimumFont),
                Clipped: VisualRules.ClippedTexts(card),
                Outside: Blocks(card)
                    .Where(b => b.TransformToAncestor(card).TransformBounds(new Rect(0, 0, b.ActualWidth, b.ActualHeight)).Right > edge)
                    .Select(b => b.Text)
                    .ToList(),
                Targets: VisualRules.SmallTargets(card, VisualRules.OverlayMinimumTarget));
        });

        seen.Alpha.ShouldBe(byte.MaxValue);
        seen.Small.ShouldBeEmpty();
        seen.Clipped.ShouldBeEmpty();
        seen.Outside.ShouldBeEmpty();
        seen.Targets.ShouldBeEmpty();
    }

    [Fact]
    public void A_click_reaches_the_card_without_taking_the_focus_from_the_window_being_fixed()
    {
        var seen = Sta.Run(() =>
        {
            Sta.UseTexts(longer: false, "pt-BR");
            var window = new DesktopModeCardWindow();
            nint handle = new WindowInteropHelper(window).EnsureHandle();
            nint answer = SendMessage(handle, WmMouseActivate, 0, 0);
            int back = 0, manager = 0;
            window.BackChosen += () => back++;
            window.TaskManagerChosen += () => manager++;
            window.Back.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            window.TaskManager.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            var state = (Answer: answer, Back: back, Manager: manager, BackEnabled: window.Back.IsEnabled, window.ShowActivated, window.Topmost, ButtonFocus: window.Back.Focusable || window.TaskManager.Focusable);
            window.Close();
            return state;
        });

        seen.Answer.ShouldBe(MaNoActivate);
        (seen.Back, seen.Manager).ShouldBe((1, 1));
        seen.BackEnabled.ShouldBeFalse("a second click would ask twice for Playnite");
        seen.ShowActivated.ShouldBeFalse();
        seen.Topmost.ShouldBeTrue();
        seen.ButtonFocus.ShouldBeFalse();
    }

    [Fact]
    public void When_Windows_does_not_open_the_task_manager_the_card_says_so()
    {
        var seen = Sta.Run(() =>
        {
            Sta.UseTexts(longer: false, "pt-BR");
            var window = new DesktopModeCardWindow();
            window.SayTaskManagerFailed();
            return (window.Message.Text, Expected: (string)System.Windows.Application.Current.FindResource("DesktopCard.TaskManager.Failed"));
        });

        seen.Text.ShouldBe(seen.Expected);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendMessage(nint window, int message, nint wParam, nint lParam);

    /// <summary>A on the row of the desktop mode, on the real window, never shown.</summary>
    private static OverlayWindow Ask(string language, bool longer)
    {
        Sta.UseTheme("Dark");
        Sta.UseTexts(longer, language);
        var model = new OverlayModel();
        model.ConfigureEndSession();
        model.ConfigureDesktopMode();
        model.ShowEndSession(true);
        while (model.Screen != OverlayScreen.Problem)
        {
            model.Handle(NavInput.NextTab);
        }

        model.Handle(NavInput.Down);
        model.Handle(NavInput.Confirm);
        model.ConfirmingDesktopMode.ShouldBeTrue();

        var window = new OverlayWindow();
        window.ConfirmLayer.LayoutTransform = Transform.Identity;
        window.Render(model, new OverlayView("Streaming to Tablet", false, null, OverlayNoteKind.Ok, false, true, true, null, null, null));
        var content = (FrameworkElement)window.Content;
        content.Measure(new Size(1920, 1080));
        content.Arrange(new Rect(0, 0, 1920, 1080));
        content.UpdateLayout();
        window.ConfirmLayer.Visibility.ShouldBe(Visibility.Visible);
        return window;
    }

    private static Border Card(string language, bool longer)
    {
        Sta.UseTexts(longer, language);
        var card = (Border)new DesktopModeCardWindow().Content;
        card.LayoutTransform = Transform.Identity;
        card.Measure(new Size(4000, 2000));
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

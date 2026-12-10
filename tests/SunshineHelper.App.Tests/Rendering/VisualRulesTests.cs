using System.Windows;
using System.Windows.Controls;
using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>
/// E37c (ADR 0048, L2): the rules read from the visual tree. First each rule is proved on a small made-up screen
/// that breaks it (a rule that never fires proves nothing); then every real screen is checked against the baseline.
/// </summary>
[Collection(Sta.Collection)]
public sealed class VisualRulesTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sh-rules-" + Guid.NewGuid().ToString("N"));

    public VisualRulesTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Each_rule_catches_the_element_that_breaks_it()
    {
        var (small, unnamed, clipped, font, focus, fine) = Sta.Run(() =>
        {
            Sta.EnsureApplication();
            var canvas = new Canvas { Width = 600, Height = 400 };
            Place(canvas, new Button { Content = "Fine", Width = 80, Height = 48 }, 10, 300);
            Place(canvas, new Button { Content = "ok", Width = 20, Height = 20 }, 120, 10);
            Place(canvas, new Button { Width = 80, Height = 48 }, 200, 10);
            Place(canvas, new TextBlock { Text = "A text far too long for its box", Width = 40, FontSize = 20, TextWrapping = TextWrapping.NoWrap }, 10, 100);
            Place(canvas, new TextBlock { Text = "tiny", FontSize = 8 }, 10, 160);
            Place(canvas, new Button { Content = "Second stop", Width = 80, Height = 48 }, 10, 200);
            Place(canvas, new Button { Content = "Third stop", Width = 80, Height = 48 }, 10, 250);
            Place(canvas, new Button { Content = "Back up", Width = 80, Height = 48 }, 10, 120);
            canvas.Measure(new Size(600, 400));
            canvas.Arrange(new Rect(0, 0, 600, 400));
            canvas.UpdateLayout();

            return (
                VisualRules.SmallTargets(canvas, VisualRules.MinimumTarget),
                VisualRules.UnnamedTargets(canvas),
                VisualRules.ClippedTexts(canvas),
                VisualRules.SmallFonts(canvas, 10),
                VisualRules.FocusJumpsBack(canvas),
                VisualRules.ClippedTexts(Hidden()));
        });

        small.ShouldHaveSingleItem().ShouldContain("20x20");
        unnamed.ShouldHaveSingleItem().ShouldContain("80x48");
        clipped.ShouldHaveSingleItem().ShouldContain("A text far");
        font.ShouldHaveSingleItem().ShouldContain("tiny");
        focus.ShouldHaveSingleItem().ShouldContain("Back up");
        fine.ShouldBeEmpty("a collapsed element is not on the screen, so it cannot be cut");
    }

    [Fact]
    public async Task Every_screen_stays_within_its_rule_baseline()
    {
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        try
        {
            var found = Sta.Run(() => CollectEverything(host));

            RuleBaseline.Check(found).ShouldBeNull();
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    private static Dictionary<string, IReadOnlyList<string>> CollectEverything(AppHost host)
    {
        var found = new Dictionary<string, IReadOnlyList<string>>();
        try
        {
            foreach (string page in PageLayout.PageNames)
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), page);
                found[page + "|targets"] = VisualRules.SmallTargets(content, VisualRules.MinimumTarget);
                found[page + "|names"] = VisualRules.UnnamedTargets(content);
                found[page + "|clipped"] = VisualRules.ClippedTexts(content);
                found[page + "|focus"] = VisualRules.FocusJumpsBack(content);
            }

            foreach (string screen in OverlayLayout.ScreenNames)
            {
                var window = OverlayLayout.Open(screen);
                found["Overlay-" + screen + "|targets"] = [.. OverlayLayout.Rows(window).Where(r => r.ActualHeight < VisualRules.OverlayMinimumTarget - 0.5).Select(VisualRules.Describe)];
                found["Overlay-" + screen + "|font"] = VisualRules.SmallFonts(window.PanelBorder, VisualRules.OverlayMinimumFont);
                found["Overlay-" + screen + "|clipped"] = VisualRules.ClippedTexts(window.PanelBorder);
            }

            // The same screens with every text 40% longer: nothing may get cut because of the language.
            Sta.UseTexts(longer: true);
            foreach (string page in PageLayout.PageNames)
            {
                found[page + "|clipped-long"] = VisualRules.ClippedTexts(PageLayout.Open(host, new FakeMainWindowEnvironment(), page));
            }

            foreach (string screen in OverlayLayout.ScreenNames)
            {
                found["Overlay-" + screen + "|clipped-long"] = VisualRules.ClippedTexts(OverlayLayout.Open(screen).PanelBorder);
            }
        }
        finally
        {
            Sta.UseTexts(longer: false);
        }

        return found;
    }

    private static void Place(Canvas canvas, UIElement element, double x, double y)
    {
        Canvas.SetLeft(element, x);
        Canvas.SetTop(element, y);
        canvas.Children.Add(element);
    }

    private static Canvas Hidden()
    {
        var canvas = new Canvas { Width = 100, Height = 100, Visibility = Visibility.Collapsed };
        Place(canvas, new TextBlock { Text = "Hidden and far too long for its box", Width = 10 }, 0, 0);
        canvas.Measure(new Size(100, 100));
        canvas.Arrange(new Rect(0, 0, 100, 100));
        return canvas;
    }
}

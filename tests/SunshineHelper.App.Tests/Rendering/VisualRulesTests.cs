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

    /// <summary>D-GERAL-TEXTO-CORTADO: a horizontal stack gives the text all the width it asks for, so the text is whole and
    /// the box around it is what cuts it.</summary>
    [Fact]
    public void A_text_cut_by_the_box_around_it_is_caught()
    {
        var (cut, whole) = Sta.Run(() =>
        {
            Sta.EnsureApplication();
            return (VisualRules.ClippedTexts(Row(80)), VisualRules.ClippedTexts(Row(600)));
        });

        cut.ShouldHaveSingleItem().ShouldContain("A text far");
        whole.ShouldBeEmpty();

        static Border Row(double width)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(new TextBlock { Text = "A text far too long for its box", FontSize = 20 });
            var box = new Border { Width = width, Child = row };
            box.Measure(new Size(800, 100));
            box.Arrange(new Rect(0, 0, 800, 100));
            return box;
        }
    }

    /// <summary>D-GERAL-TEXTO-CORTADO: the label of a switch goes to the next line when it does not fit, and stays on one
    /// line (at the height of the switch) when it does.</summary>
    [Fact]
    public void The_label_of_a_switch_wraps_instead_of_being_cut()
    {
        var (narrow, wide, cut) = Sta.Run(() =>
        {
            Sta.EnsureApplication();
            var (small, large) = (Switch(200), Switch(800));
            return (small.ActualHeight, large.ActualHeight, VisualRules.ClippedTexts(small));
        });

        cut.ShouldBeEmpty();
        wide.ShouldBe(VisualRules.MinimumTarget, 0.5);
        narrow.ShouldBeGreaterThan(wide);

        static System.Windows.Controls.CheckBox Switch(double width)
        {
            var box = new System.Windows.Controls.CheckBox { Content = "A label far too long for one line of this narrow box" };
            var panel = new StackPanel { Width = width };
            panel.Children.Add(box);
            panel.Measure(new Size(width, 400));
            panel.Arrange(new Rect(0, 0, width, 400));
            panel.UpdateLayout();
            return box;
        }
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

            // The app's other language, then every text 40% longer: nothing may get cut because of the language.
            Sta.UseTexts(longer: false, "pt-BR");
            foreach (string page in PageLayout.PageNames)
            {
                found[page + "|clipped-pt"] = VisualRules.ClippedTexts(PageLayout.Open(host, new FakeMainWindowEnvironment(), page));
            }

            foreach (string screen in OverlayLayout.ScreenNames)
            {
                found["Overlay-" + screen + "|clipped-pt"] = VisualRules.ClippedTexts(OverlayLayout.Open(screen).PanelBorder);
            }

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

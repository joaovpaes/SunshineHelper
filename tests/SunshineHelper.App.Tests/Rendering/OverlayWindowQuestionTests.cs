using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.DesktopWindows;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>CE4: the question before Y says when the program was already open before the stream, and every reason a button of the
/// Windows tab can refuse has a text.</summary>
[Collection(Sta.Collection)]
public sealed class OverlayWindowQuestionTests
{
    private static readonly DateTimeOffset _streamStart = new(2026, 1, 1, 20, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("pt-BR")]
    [InlineData("en")]
    public void The_question_about_a_program_opened_before_the_stream_is_its_own_and_fits_the_screen(string language)
    {
        var seen = Sta.Run(() =>
        {
            var before = Ask(_streamStart.AddHours(-1), language);
            var during = Ask(_streamStart.AddMinutes(1), language);
            string Text(string key) => (string)System.Windows.Application.Current.FindResource(key);
            return (Before: before, During: during, Own: Text("Overlay.Windows.Confirm.EndOpenedBeforeText"), Usual: Text("Overlay.Windows.Confirm.EndText"));
        });

        seen.Before.Texts.ShouldContain(seen.Own);
        seen.Before.Texts.ShouldNotContain(seen.Usual);
        seen.During.Texts.ShouldContain(seen.Usual);
        seen.During.Texts.ShouldNotContain(seen.Own);
        seen.Before.Height.ShouldBeInRange(1, 1080);
    }

    [Theory]
    [InlineData("pt-BR")]
    [InlineData("en")]
    public void Every_reason_to_refuse_a_button_has_a_text(string language)
    {
        string[] missing = Sta.Run(() =>
        {
            Sta.UseTexts(longer: false, language);
            return Enum.GetValues<WindowActionBlock>()
                .Where(block => block != WindowActionBlock.None)
                .Select(block => "Overlay.Windows.Block." + block)
                .Where(key => System.Windows.Application.Current.TryFindResource(key) is not string { Length: > 0 })
                .ToArray();
        });

        missing.ShouldBeEmpty();
    }

    /// <summary>Presses Y on a browser that started at <paramref name="startedAt"/>, on the real window, never shown.</summary>
    private static (IReadOnlyList<string> Texts, double Height) Ask(DateTimeOffset startedAt, string language)
    {
        Sta.UseTheme("Dark");
        Sta.UseTexts(longer: false, language);
        var settings = AppSettings.CreateDefault() with { Features = new FeatureSettings().With(FeatureCatalog.EndOpenedBeforeKey, true) };
        var browser = new DesktopWindow(1, "News", new ProcessIdentity(20, "chrome", startedAt), false, false) { InWindowsFolder = false };
        var model = new OverlayModel();
        model.ConfigureWindows(new WindowsModel([browser], new WindowRules(settings, _streamStart)));
        while (model.Screen != OverlayScreen.Windows)
        {
            model.Handle(NavInput.NextTab);
        }

        model.Handle(NavInput.Y);
        model.Windows!.Confirming.ShouldBe(WindowAction.End);

        var window = new OverlayWindow();
        window.ConfirmLayer.LayoutTransform = Transform.Identity;
        window.Render(model, new OverlayView("Streaming to Tablet", false, null, OverlayNoteKind.Ok, false, true, true, null, null, null));
        var content = (FrameworkElement)window.Content;
        content.Measure(new Size(1920, 1080));
        content.Arrange(new Rect(0, 0, 1920, 1080));
        content.UpdateLayout();

        window.ConfirmLayer.Visibility.ShouldBe(Visibility.Visible);
        return ([.. Blocks(window.ConfirmCard).Select(block => block.Text)], window.ConfirmCard.ActualHeight);
    }

    private static IEnumerable<TextBlock> Blocks(DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, i);
            if (child is TextBlock block)
            {
                yield return block;
            }

            foreach (TextBlock below in Blocks(child))
            {
                yield return below;
            }
        }
    }
}

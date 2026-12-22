using System.Windows;
using System.Windows.Controls.Primitives;
using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.Domain.Settings;
using Xunit;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;
using ListBox = System.Windows.Controls.ListBox;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>E18j: the General screen as in the prototype: the guide callout and the short list.</summary>
[Collection(Sta.Collection)]
public sealed class GeneralPageTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sh-general-" + Guid.NewGuid().ToString("N"));

    public GeneralPageTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task The_callout_button_opens_the_tuning_guide()
    {
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        try
        {
            var environment = new FakeMainWindowEnvironment();
            Sta.Run(() =>
            {
                var content = PageLayout.Open(host, environment, "General");
                ((Button)content.FindName("GuideButton")).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                return true;
            });

            environment.Calls.ShouldBe(["OpenLink " + MainWindow.TuningGuide.AbsoluteUri]);
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task The_switches_sit_in_features_and_debug_and_the_empty_testing_card_hides()
    {
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        try
        {
            var environment = new FakeMainWindowEnvironment();
            var seen = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, environment, "General");
                string[] Keys(string list) =>
                    [.. ((System.Windows.Controls.Panel)content.FindName(list)).Children.OfType<CheckBox>().Select(b => (string)b.Tag)];
                Visibility Shown(string panel) => ((FrameworkElement)content.FindName(panel)).Visibility;
                return (Preferences: Keys("PreferencesList"), Debug: Keys("DebugList"), Testing: Keys("FeaturesList"),
                    PreferencesShown: Shown("PreferencesPanel"), DebugShown: Shown("DebugPanel"), TestingShown: Shown("FeaturesPanel"));
            });

            seen.Preferences.Length.ShouldBe(5);
            seen.Debug.ShouldBe(["diagnostics.markProblem", "diagnostics.eventIds"]);
            seen.Testing.ShouldBeEmpty();
            seen.PreferencesShown.ShouldBe(Visibility.Visible);
            seen.DebugShown.ShouldBe(Visibility.Visible);
            seen.TestingShown.ShouldBe(Visibility.Collapsed);
            environment.Calls.ShouldBeEmpty("showing the page changes nothing");
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Theory]
    [InlineData(null, 0)]
    [InlineData("light", 1)]
    [InlineData("dark", 2)]
    public async Task The_segment_shows_the_chosen_theme(string? theme, int segment)
    {
        var settings = AppSettings.CreateDefault() with { Theme = theme };
        var host = await AppHost.StartOfflineAsync(settings, _folder);
        try
        {
            var environment = new FakeMainWindowEnvironment();
            int seen = Sta.Run(() =>
                ((ListBox)PageLayout.Open(host, environment, "General").FindName("ThemeBox")).SelectedIndex);

            seen.ShouldBe(segment);
            environment.Calls.ShouldBeEmpty("showing the page changes nothing");
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Theory]
    [InlineData(null, 0)]
    [InlineData("pt-BR", 1)]
    [InlineData("en", 2)]
    public async Task The_segment_shows_the_chosen_language(string? language, int segment)
    {
        var settings = AppSettings.CreateDefault() with { Language = language };
        var host = await AppHost.StartOfflineAsync(settings, _folder);
        try
        {
            var environment = new FakeMainWindowEnvironment();
            var seen = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, environment, "General");
                return (((ListBox)content.FindName("LanguageBox")).SelectedIndex,
                    ((CheckBox)content.FindName("StartWithWindowsBox")).IsChecked);
            });

            seen.ShouldBe((segment, false));
            environment.Calls.ShouldBeEmpty("showing the page changes nothing");
        }
        finally
        {
            await host.DisposeAsync();
        }
    }
}

using System.Windows;
using System.Windows.Controls.Primitives;
using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Domain.Transitions;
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
    public async Task The_switches_sit_in_features_debug_and_testing()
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
                return (Preferences: Keys("PreferencesList"), Stores: Keys("StoresSwitch"), Debug: Keys("DebugList"), Testing: Keys("FeaturesList"),
                    PreferencesShown: Shown("PreferencesPanel"), DebugShown: Shown("DebugPanel"), TestingShown: Shown("FeaturesPanel"));
            });

            seen.Preferences.Length.ShouldBe(4);
            seen.Stores.ShouldBe(["transitions.silentLaunchers"]);
            seen.Debug.ShouldBe(["diagnostics.markProblem", "diagnostics.eventIds"]);
            seen.Testing.ShouldBe(["closeGame.endStuck", "transitions.curtainExit", "closeGame.endLeftovers", "overlay.endOpenedBefore", "overlay.desktopMode"]);
            seen.PreferencesShown.ShouldBe(Visibility.Visible);
            seen.DebugShown.ShouldBe(Visibility.Visible);
            seen.TestingShown.ShouldBe(Visibility.Visible);
            environment.Calls.ShouldBeEmpty("showing the page changes nothing");
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task The_stores_card_has_a_switch_only_for_the_stores_that_open_silently()
    {
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        try
        {
            var environment = new FakeMainWindowEnvironment();
            var seen = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, environment, "General");
                return (Rows: ((System.Windows.Controls.Panel)content.FindName("StoresList")).Children.Count,
                    Boxes: StoreBoxes(content).Select(b => (b.Tag, b.IsChecked, b.IsEnabled)).ToArray());
            });

            seen.Rows.ShouldBe(13);
            seen.Boxes.ShouldBe(
            [
                (CurtainLauncher.Steam, true, true),
                (CurtainLauncher.Ea, false, true),
                (CurtainLauncher.BattleNet, false, true),
                (CurtainLauncher.Itch, false, false),
            ]);
            environment.Calls.ShouldBeEmpty("showing the page changes nothing");
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task With_the_main_switch_off_the_stores_keep_their_choice_and_cannot_be_changed()
    {
        var settings = AppSettings.CreateDefault();
        settings = settings with { Features = settings.Features.With("transitions.silentLaunchers", false) };
        var host = await AppHost.StartOfflineAsync(settings, _folder);
        try
        {
            var boxes = Sta.Run(() => StoreBoxes(PageLayout.Open(host, new FakeMainWindowEnvironment(), "General"))
                .Select(b => (b.IsChecked, b.IsEnabled)).ToArray());

            boxes[0].ShouldBe((true, false));
            boxes.ShouldAllBe(b => !b.IsEnabled);
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task Turning_a_store_on_saves_that_choice_alone()
    {
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        try
        {
            Sta.Run(() =>
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "General");
                return Change(StoreBoxes(content).Single(b => b.Tag is CurtainLauncher.Ea), on: true, () => host.Settings.Current.Launcher.SilentOpen.Count > 0);
            }).ShouldBeTrue("the choice is saved");

            host.Settings.Current.Launcher.SilentOpen.ShouldBe(new Dictionary<string, bool> { ["ea"] = true });
            host.Settings.Current.Features.IsEnabled("transitions.silentLaunchers").ShouldBeTrue();
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task Turning_the_main_switch_off_disables_the_stores_at_once()
    {
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        try
        {
            Sta.Run(() =>
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "General");
                var main = ((System.Windows.Controls.Panel)content.FindName("StoresSwitch")).Children.OfType<CheckBox>().Single();
                return Change(main, on: false, () => StoreBoxes(content).All(b => !b.IsEnabled));
            }).ShouldBeTrue("the rows follow the main switch without reopening the page");

            host.Settings.Current.Features.IsEnabled("transitions.silentLaunchers").ShouldBeFalse();
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    /// <summary>Flips the switch as a click does and lets the window's thread work until <paramref name="done"/> (10 s at most).</summary>
    private static bool Change(CheckBox box, bool on, Func<bool> done)
    {
        var dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
        dispatcher.Invoke(() => box.IsChecked = on);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (!done() && clock.Elapsed < TimeSpan.FromSeconds(10))
        {
            dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background);
            Thread.Sleep(10);
        }

        return done();
    }

    private static IEnumerable<CheckBox> StoreBoxes(FrameworkElement content) =>
        ((System.Windows.Controls.Panel)content.FindName("StoresList")).Children.OfType<System.Windows.Controls.Border>()
            .SelectMany(row => ((System.Windows.Controls.DockPanel)row.Child).Children.OfType<System.Windows.Controls.StackPanel>())
            .SelectMany(part => part.Children.OfType<CheckBox>());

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

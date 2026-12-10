using System.Windows;
using System.Windows.Controls;
using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Settings;
using Xunit;
using CheckBox = System.Windows.Controls.CheckBox;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>E18f: what the rows of the Controller screen show for the saved settings.</summary>
[Collection(Sta.Collection)]
public sealed class ControllerPageTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sh-controller-" + Guid.NewGuid().ToString("N"));

    public ControllerPageTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory]
    [InlineData(true, false, true, false, Visibility.Visible)]
    [InlineData(false, false, false, true, Visibility.Collapsed)]
    [InlineData(false, true, true, true, Visibility.Collapsed)]
    public async Task The_freeze_row_is_locked_on_only_with_the_mandatory_freeze(
        bool mandatory, bool pauseGame, bool shownChecked, bool canChange, Visibility chip)
    {
        var settings = AppSettings.CreateDefault();
        settings = settings with
        {
            Features = settings.Features.With(FeatureCatalog.FreezeFirstKey, mandatory),
            Controller = settings.Controller with { Overlay = settings.Controller.Overlay with { PauseGame = pauseGame } },
        };
        var host = await AppHost.StartOfflineAsync(settings, _folder);
        try
        {
            var row = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Controller");
                var box = (CheckBox)content.FindName("FreezeBox");
                return (Checked: box.IsChecked, box.IsEnabled, Chip: ((Border)content.FindName("FreezeChip")).Visibility);
            });

            row.ShouldBe(((bool?)shownChecked, canChange, chip));
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_mute_switch_follows_its_feature(bool on)
    {
        var settings = AppSettings.CreateDefault();
        settings = settings with { Features = settings.Features.With(FeatureCatalog.MutePlayniteDuringGameKey, on) };
        var host = await AppHost.StartOfflineAsync(settings, _folder);
        try
        {
            bool? shown = Sta.Run(() =>
                ((CheckBox)PageLayout.Open(host, new FakeMainWindowEnvironment(), "Controller").FindName("MutePlayniteBox")).IsChecked);

            shown.ShouldBe(on);
        }
        finally
        {
            await host.DisposeAsync();
        }
    }
}

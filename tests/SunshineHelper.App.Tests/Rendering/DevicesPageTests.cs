using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.Domain.Settings;
using Xunit;
using Button = System.Windows.Controls.Button;
using TextBox = System.Windows.Controls.TextBox;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>E18h: a device row opens the Profiles screen, which for a device without a profile
/// of its own is a new one already named after it.</summary>
[Collection(Sta.Collection)]
public sealed class DevicesPageTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sh-devices-" + Guid.NewGuid().ToString("N"));

    public DevicesPageTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task A_device_without_a_profile_offers_one_and_its_row_starts_it()
    {
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        try
        {
            await host.Devices.RecordConnectionAsync("Steam Deck", profileName: null, default, CancellationToken.None);

            var (buttons, name) = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Devices");
                var line = (Border)((Panel)content.FindName("DevicesList")).Children[0];
                var inLine = ((DockPanel)line.Child).Children.OfType<Button>().ToList();
                inLine[^1].RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                return (inLine.Count, ((TextBox)content.FindName("ProfileNameBox")).Text);
            });

            buttons.ShouldBe(3, "forget, create profile and the row itself");
            name.ShouldBe("Steam Deck");
        }
        finally
        {
            await host.DisposeAsync();
        }
    }
}

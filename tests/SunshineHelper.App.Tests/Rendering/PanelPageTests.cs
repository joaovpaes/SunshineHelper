using System.Windows;
using System.Windows.Controls;
using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>E18m: the Dashboard as in the prototype: the band of the stream and four blocks.</summary>
[Collection(Sta.Collection)]
public sealed class PanelPageTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sh-panel-" + Guid.NewGuid().ToString("N"));

    public PanelPageTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static readonly string[] s_blockNames = ["ResolutionValue", "HdrValue", "FpsValue", "PlayniteValue"];

    private static string TextOf(FrameworkElement content, string name) => ((TextBlock)content.FindName(name)).Text;

    [Fact]
    public async Task Without_a_stream_the_blocks_show_a_dash_and_there_are_no_buttons()
    {
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        try
        {
            var seen = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Panel");
                return (
                    Title: TextOf(content, "StatusText"),
                    Values: s_blockNames.Select(n => TextOf(content, n)).ToList(),
                    Actions: ((UIElement)content.FindName("HeroActions")).Visibility);
            });

            seen.Values.ShouldAllBe(v => v == "—");
            seen.Actions.ShouldBe(Visibility.Collapsed);
            seen.Title.ShouldNotBeNullOrWhiteSpace();
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task During_a_stream_the_band_names_the_device_and_the_blocks_show_what_is_in_effect()
    {
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        try
        {
            var status = new SessionStatus(SessionStatusKind.Active, "XBOX · Sala", "sala-4k", new DateTimeOffset(2026, 12, 11, 21, 14, 0, TimeSpan.Zero))
            {
                Active = new ActiveEnvironment
                {
                    ProfileId = "sala-4k",
                    Environment = new DesiredEnvironment { Resolution = new Resolution(3840, 2160), Hdr = true, FpsLimit = 60 },
                },
            };
            var seen = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Panel", status: status);
                return (
                    Title: TextOf(content, "StatusText"),
                    Resolution: TextOf(content, "ResolutionValue"),
                    Hdr: TextOf(content, "HdrValue"),
                    Fps: TextOf(content, "FpsValue"),
                    Actions: ((UIElement)content.FindName("HeroActions")).Visibility);
            });

            seen.Title.ShouldBe("XBOX · Sala");
            seen.Resolution.ShouldBe("3840 × 2160");
            seen.Hdr.ShouldNotBe("—");
            seen.Fps.ShouldContain("60");
            seen.Actions.ShouldBe(Visibility.Visible);
        }
        finally
        {
            await host.DisposeAsync();
        }
    }
}

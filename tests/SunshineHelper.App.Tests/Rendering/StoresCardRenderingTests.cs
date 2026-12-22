using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>
/// The whole "Game stores" card (E24d): the reference picture of the General page only reaches its first line. The fake PC
/// has no itch.io, so its row also draws the "not found" state.
/// </summary>
[Collection(Sta.Collection)]
public sealed class StoresCardRenderingTests : IDisposable
{
    private static readonly Size _tallWindow = new(1240, 2400);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "shtests", Guid.NewGuid().ToString("N"));

    public StoresCardRenderingTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory]
    [InlineData("on", "Dark")]
    [InlineData("on", "Light")]
    [InlineData("off", "Dark")]
    [InlineData("off", "Light")]
    public async Task The_stores_card_matches_its_reference_picture(string mainSwitch, string theme)
    {
        var host = await AppHost.StartOfflineAsync(SettingsWith(mainSwitch == "on"), _folder);
        try
        {
            string? problem = Sta.Run(() => ReferencePictures.Compare($"general-stores-{mainSwitch}-{theme.ToLowerInvariant()}-100", Draw(host, theme)));

            (problem ?? string.Empty).ShouldBeEmpty();
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    internal static AppSettings SettingsWith(bool mainSwitch)
    {
        var settings = AppSettings.CreateDefault();
        return settings with { Features = settings.Features.With("transitions.silentLaunchers", mainSwitch) };
    }

    internal static BitmapSource Draw(AppHost host, string theme, string language = "en")
    {
        var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "General", theme);
        try
        {
            Sta.UseTexts(longer: false, language);
            content.Measure(_tallWindow);
            content.Arrange(new Rect(_tallWindow));
            content.UpdateLayout();

            var page = new RenderTargetBitmap((int)_tallWindow.Width, (int)_tallWindow.Height, 96, 96, PixelFormats.Pbgra32);
            page.Render(content);
            var card = (FrameworkElement)content.FindName("StoresPanel");
            Point corner = card.TranslatePoint(default, content);
            var picture = new CroppedBitmap(page, new Int32Rect((int)corner.X, (int)corner.Y, (int)Math.Ceiling(card.ActualWidth), (int)Math.Ceiling(card.ActualHeight)));
            picture.Freeze();
            return picture;
        }
        finally
        {
            Sta.UseTexts(longer: false);
        }
    }
}

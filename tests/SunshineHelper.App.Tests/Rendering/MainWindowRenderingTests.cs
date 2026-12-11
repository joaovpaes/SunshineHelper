using System.Security.Cryptography;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Devices;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>
/// E37a (ADR 0048): the real main window, with the offline host and fixed answers for what it reads from the PC,
/// draws every page off screen and gives the same picture twice. The images of the L2 tests (E37b/c) stand on this.
/// </summary>
[Collection(Sta.Collection)]
public sealed class MainWindowRenderingTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sh-window-" + Guid.NewGuid().ToString("N"));

    public MainWindowRenderingTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static readonly string[] _pageNames = PageLayout.PageNames;

    public static TheoryData<string> Pages() => [.. _pageNames];

    [Theory]
    [MemberData(nameof(Pages))]
    public async Task Every_page_draws_the_same_picture_twice_and_touches_nothing_of_the_pc(string page)
    {
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        var environment = new FakeMainWindowEnvironment();
        try
        {
            var (first, second) = Sta.Run(() => (Hash(Draw(host, environment, page)), Hash(Draw(host, environment, page))));

            first.ShouldBe(second);
            environment.Calls.ShouldBeEmpty("the window may only ask the fake, never the PC");
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    public static TheoryData<string, string, int> Matrix()
    {
        var data = new TheoryData<string, string, int>();
        foreach (string page in _pageNames)
        {
            foreach (string theme in new[] { "Dark", "Light" })
            {
                foreach (int dpi in new[] { 96, 144 })
                {
                    data.Add(page, theme, dpi);
                }
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Matrix))]
    public async Task Every_page_matches_its_reference_picture(string page, string theme, int dpi)
    {
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        try
        {
            string name = $"{page.ToLowerInvariant()}-{theme.ToLowerInvariant()}-{dpi * 100 / 96}";
            string? problem = Sta.Run(() => ReferencePictures.Compare(name, Draw(host, new FakeMainWindowEnvironment(), page, theme, dpi)));

            (problem ?? string.Empty).ShouldBeEmpty();
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    /// <summary>The dashboard in the states that bring warnings: a stream missing one module, and a failed restore.</summary>
    [Theory]
    [InlineData("active", "Dark", 96)]
    [InlineData("active", "Light", 96)]
    [InlineData("attention", "Dark", 96)]
    [InlineData("attention", "Light", 96)]
    public async Task The_dashboard_matches_its_reference_picture_in_each_state(string state, string theme, int dpi)
    {
        var status = state == "active"
            ? new SessionStatus(SessionStatusKind.Active, "Tablet", "tablet")
            {
                NotAppliedModules = ["hdr"],
                Active = new ActiveEnvironment
                {
                    ProfileId = "tablet",
                    Environment = new DesiredEnvironment { Resolution = new Resolution(2560, 1600), FpsLimit = 60 },
                },
            }
            : new SessionStatus(SessionStatusKind.NeedsAttention, "Tablet", "tablet");
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        try
        {
            string name = $"panel-{state}-{theme.ToLowerInvariant()}-{dpi * 100 / 96}";
            string? problem = Sta.Run(() => ReferencePictures.Compare(name, Draw(host, new FakeMainWindowEnvironment(), "Panel", theme, dpi, status)));

            (problem ?? string.Empty).ShouldBeEmpty();
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    /// <summary>Profiles with cards and summary: the references of the page itself only draw the empty state.</summary>
    [Theory]
    [InlineData("Dark", 96)]
    [InlineData("Light", 96)]
    public async Task The_profiles_page_with_profiles_matches_its_reference_picture(string theme, int dpi)
    {
        ClientProfile Make(string id, string name, string client, Resolution? size, bool? hdr, int? fps, bool revert) => new()
        {
            Id = id,
            Name = name,
            Match = new ClientMatchRule { ClientNames = [client] },
            RevertOnDisconnect = revert,
            Display = new DisplayProfileSettings
            {
                Resolution = size is null ? new ProfileValue<Resolution> { Mode = ProfileValueMode.Leave } : new ProfileValue<Resolution> { Mode = ProfileValueMode.Fixed, FixedValue = size },
                Hdr = hdr is null ? new ProfileValue<bool> { Mode = ProfileValueMode.FollowClient } : new ProfileValue<bool> { Mode = ProfileValueMode.Fixed, FixedValue = hdr.Value },
                FpsLimit = fps is null ? new ProfileValue<int> { Mode = ProfileValueMode.Leave } : new ProfileValue<int> { Mode = ProfileValueMode.Fixed, FixedValue = fps.Value },
            },
        };

        var settings = AppSettings.CreateDefault() with
        {
            Profiles =
            [
                Make("sala", "Sala 4K HDR", "XBOX", new Resolution(3840, 2160), true, 60, false),
                Make("portatil", "Portátil 1080p", "Celular", new Resolution(1920, 1080), false, 60, true),
                Make("deck", "Deck 800p", "Steam Deck", new Resolution(1280, 800), null, 40, false),
            ],
            DefaultProfileId = "sala",
        };
        var host = await AppHost.StartOfflineAsync(settings, _folder);
        try
        {
            string name = $"profiles-three-{theme.ToLowerInvariant()}-{dpi * 100 / 96}";
            string? problem = Sta.Run(() => ReferencePictures.Compare(name, Draw(host, new FakeMainWindowEnvironment(), "Profiles", theme, dpi)));

            (problem ?? string.Empty).ShouldBeEmpty();
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task A_changed_picture_or_a_missing_reference_fails()
    {
        ReferencePictures.Accepting.ShouldBeFalse("this test must not rewrite the references");
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        try
        {
            var (changed, missing) = Sta.Run(() =>
            {
                var picture = Draw(host, new FakeMainWindowEnvironment(), "Panel", "Dark", 96);
                byte[] pixels = ReferencePictures.Pixels(picture);
                for (int y = 100; y < 200; y++)
                {
                    for (int x = 100; x < 300; x++)
                    {
                        int i = ((y * picture.PixelWidth) + x) * 4;
                        pixels[i] = 0;
                        pixels[i + 1] = 0;
                        pixels[i + 2] = 255;
                        pixels[i + 3] = 255;
                    }
                }

                var edited = BitmapSource.Create(picture.PixelWidth, picture.PixelHeight, 96, 96, PixelFormats.Pbgra32, null, pixels, picture.PixelWidth * 4);
                return (ReferencePictures.Compare("panel-dark-100", edited), ReferencePictures.Compare("no-such-screen-dark-100", picture));
            });

            changed.ShouldNotBeNull("a red block on the screen is a visual change");
            missing.ShouldNotBeNull();
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    /// <summary>The references only draw the empty list, so the rows are checked by the rules.</summary>
    [Fact]
    public async Task The_devices_list_names_each_row_and_cuts_no_text()
    {
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        try
        {
            await host.Devices.RecordConnectionAsync("Tablet", "tablet", new DeviceDisplay(2560, 1600, true), CancellationToken.None);
            await host.Devices.RecordConnectionAsync("Living room TV", profileName: null, default, CancellationToken.None);

            var (names, clipped, unnamed) = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Devices");
                var list = (Panel)content.FindName("DevicesList");
                return (list.Children.Cast<Border>()
                        .Select(line => AutomationProperties.GetName(((DockPanel)line.Child).Children.OfType<System.Windows.Controls.Button>().Last()))
                        .ToList(),
                    VisualRules.ClippedTexts(content),
                    VisualRules.UnnamedTargets(content));
            });

            names.Count.ShouldBe(2);
            names.ShouldContain(n => n.StartsWith("Tablet, ", StringComparison.Ordinal));
            clipped.ShouldBeEmpty();
            unnamed.ShouldBeEmpty();
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task The_pages_are_different_from_each_other()
    {
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        try
        {
            var hashes = Sta.Run(() => _pageNames.Select(p => Hash(Draw(host, new FakeMainWindowEnvironment(), p))).ToList());

            hashes.Distinct().Count().ShouldBe(hashes.Count, "each page shows its own title and card");
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    private static RenderTargetBitmap Draw(AppHost host, IMainWindowEnvironment environment, string page, string theme = "Dark", int dpi = 96, SessionStatus? status = null)
    {
        var content = PageLayout.Open(host, environment, page, theme, status);
        double scale = dpi / 96.0;
        var bitmap = new RenderTargetBitmap((int)(PageLayout.WindowSize.Width * scale), (int)(PageLayout.WindowSize.Height * scale), dpi, dpi, PixelFormats.Pbgra32);
        bitmap.Render(content);
        bitmap.Freeze();
        return bitmap;
    }

    private static string Hash(BitmapSource bitmap)
    {
        int stride = bitmap.PixelWidth * 4;
        var bytes = new byte[stride * bitmap.PixelHeight];
        bitmap.CopyPixels(bytes, stride, 0);
        return Convert.ToHexString(SHA256.HashData(bytes));
    }
}

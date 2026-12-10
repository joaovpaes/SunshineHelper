using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Playnite;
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

    private static readonly string[] _pageNames = ["Panel", "Profiles", "Devices", "Controller", "Shortcuts", "Log", "General"];

    public static TheoryData<string> Pages() => [.. _pageNames];

    [Theory]
    [MemberData(nameof(Pages))]
    public async Task Every_page_draws_the_same_picture_twice_and_touches_nothing_of_the_pc(string page)
    {
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        var environment = new FakeEnvironment();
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

    [Fact]
    public async Task The_pages_are_different_from_each_other()
    {
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        try
        {
            var hashes = Sta.Run(() => _pageNames.Select(p => Hash(Draw(host, new FakeEnvironment(), p))).ToList());

            hashes.Distinct().Count().ShouldBe(hashes.Count, "each page shows its own title and card");
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    private static RenderTargetBitmap Draw(AppHost host, IMainWindowEnvironment environment, string page)
    {
        Sta.UseTheme("Dark");
        var window = new MainWindow(host, environment);
        var content = (FrameworkElement)window.Content;
        var nav = (ListBox)content.FindName("NavList");
        nav.SelectedItem = nav.Items.Cast<ListBoxItem>().Single(i => (string)i.Tag == page);

        var size = new Size(960, 600);
        content.Measure(size);
        content.Arrange(new Rect(size));
        content.UpdateLayout();
        var bitmap = new RenderTargetBitmap(960, 600, 96, 96, PixelFormats.Pbgra32);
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

    /// <summary>Fixed answers, and a list of every question asked (so a test can tell the window stayed on the fake).</summary>
    private sealed class FakeEnvironment : IMainWindowEnvironment
    {
        public List<string> Calls { get; } = [];

        public PlayniteExtensionService Playnite { get; } = new(new NothingOnDisk(), @"X:\playnite-extension");

        public string AppDataFolder => @"X:\AppData";

        public bool IsStartupEnabled() => false;

        public void EnableStartup(string exePath) => Calls.Add("EnableStartup");

        public void DisableStartup() => Calls.Add("DisableStartup");

        public Task<ElevatedCloseSetupState> GetElevatedCloseStateAsync(CancellationToken cancellationToken) =>
            Task.FromResult(ElevatedCloseSetupState.NotAllowed);

        public Task<ElevatedCloseSetupResult> InstallElevatedCloseAsync(CancellationToken cancellationToken)
        {
            Calls.Add("InstallElevatedClose");
            return Task.FromResult(new ElevatedCloseSetupResult(ElevatedCloseSetupOutcome.Done));
        }

        public Task<ElevatedCloseSetupResult> UninstallElevatedCloseAsync(CancellationToken cancellationToken)
        {
            Calls.Add("UninstallElevatedClose");
            return Task.FromResult(new ElevatedCloseSetupResult(ElevatedCloseSetupOutcome.Done));
        }

        public bool IsRtssRunning() => false;
    }

    private sealed class NothingOnDisk : IPlayniteFiles
    {
        public bool DirectoryExists(string path) => false;

        public bool FileExists(string path) => false;

        public string? ReadText(string path) => null;

        public void ReplaceDirectory(string source, string destination) => throw new InvalidOperationException("the fake disk is read only");

        public void DeleteDirectory(string path) => throw new InvalidOperationException("the fake disk is read only");
    }
}

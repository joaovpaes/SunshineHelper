using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.Domain.Settings;
using Xunit;
using Button = System.Windows.Controls.Button;
using ListBox = System.Windows.Controls.ListBox;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>E18t2: the "Curtain card" tab of the profile editor (protótipo, tela 12).</summary>
[Collection(Sta.Collection)]
public sealed class ProfileCardTabTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sh-card-" + Guid.NewGuid().ToString("N"));

    public ProfileCardTabTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static ClientProfile Living() => new()
    {
        Id = "sala",
        Name = "Sala",
        Match = new ClientMatchRule { ClientNames = ["XBOX"] },
        Display = new DisplayProfileSettings
        {
            Resolution = new ProfileValue<Resolution> { Mode = ProfileValueMode.Leave },
            Hdr = new ProfileValue<bool> { Mode = ProfileValueMode.Leave },
            FpsLimit = new ProfileValue<int> { Mode = ProfileValueMode.Leave },
        },
    };

    private async Task<AppHost> StartAsync() =>
        await AppHost.StartOfflineAsync(
            AppSettings.CreateDefault() with { Profiles = [Living()], DefaultProfileId = "sala" }, _folder);

    private static FrameworkElement OpenCardTab(AppHost host)
    {
        var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Profiles");
        Click(content, "EditProfileButton");
        ((ListBox)content.FindName("ProfileTabs")).SelectedIndex = 1;
        return content;
    }

    private static void Click(FrameworkElement content, string name) =>
        ((Button)content.FindName(name)).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));

    private static ListBox Box(FrameworkElement content, string name) => (ListBox)content.FindName(name);

    private static bool Shown(FrameworkElement content, string name) => ((UIElement)content.FindName(name)).Visibility == Visibility.Visible;

    private static void Pick(FrameworkElement content, string box, string tag) =>
        Box(content, box).SelectedItem = Box(content, box).Items.Cast<ListBoxItem>().Single(i => (string)i.Tag == tag);

    private string Picture(string name)
    {
        string path = Path.Combine(_folder, name);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(600, 800, 96, 96, PixelFormats.Bgr32, null, new byte[600 * 800 * 4], 600 * 4)));
        using FileStream stream = File.Create(path);
        encoder.Save(stream);
        return path;
    }

    private static async Task<ProfileCurtainSettings> SavedCardAsync(AppHost host, ProfileCurtainSettings before)
    {
        // The screen saves without blocking: the settings change a moment after the click.
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (host.Settings.Current.Profiles[0].Curtain == before && DateTime.UtcNow < deadline)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        return host.Settings.Current.Profiles[0].Curtain;
    }

    [Fact]
    public async Task The_chosen_icon_and_colour_are_shown_and_saved()
    {
        var host = await StartAsync();
        try
        {
            var shown = Sta.Run(() =>
            {
                var content = OpenCardTab(host);
                var before = (
                    Page: Shown(content, "CardPage"),
                    Icons: Box(content, "CardIconBox").Items.Count,
                    Colors: Box(content, "CardColorBox").Items.Count,
                    Icon: ((ListBoxItem)Box(content, "CardIconBox").SelectedItem).Tag,
                    Image: Shown(content, "CardImageRow"));
                Pick(content, "CardIconBox", "phone");
                Pick(content, "CardColorBox", "3");
                Click(content, "SaveProfileButton");
                return before;
            });

            shown.ShouldBe((true, 6, 6, (object)"tv", false));
            var saved = await SavedCardAsync(host, new ProfileCurtainSettings());
            saved.ShouldBe(new ProfileCurtainSettings { IconId = "phone", ColorId = 3 });
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task A_chosen_picture_is_copied_and_its_name_saved()
    {
        string picture = Picture("mine.png");
        var host = await StartAsync();
        try
        {
            var removed = Sta.Run(() =>
            {
                var content = OpenCardTab(host);
                Pick(content, "CardKindBox", nameof(CurtainCardKind.Image));
                var window = (MainWindow)Window.GetWindow(content);
                window.ChooseCardImage(picture);
                var chosen = (Icons: Shown(content, "CardIconRow"), Remove: Shown(content, "RemoveCardImageButton"));
                Click(content, "SaveProfileButton");
                return chosen;
            });

            removed.ShouldBe((false, true));
            var saved = await SavedCardAsync(host, new ProfileCurtainSettings());
            saved.Kind.ShouldBe(CurtainCardKind.Image);
            host.CardImage(saved).ShouldNotBeNull();
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task A_file_that_is_not_a_picture_is_refused_with_a_message_and_remove_clears_the_picture()
    {
        string picture = Picture("mine.png");
        string text = Path.Combine(_folder, "notes.png");
        File.WriteAllText(text, "not a picture");
        var host = await StartAsync();
        try
        {
            var seen = Sta.Run(() =>
            {
                var content = OpenCardTab(host);
                Pick(content, "CardKindBox", nameof(CurtainCardKind.Image));
                var window = (MainWindow)Window.GetWindow(content);
                window.ChooseCardImage(text);
                var refused = (Error: Shown(content, "CardImageError"), Remove: Shown(content, "RemoveCardImageButton"));
                window.ChooseCardImage(picture);
                var accepted = Shown(content, "CardImageError");
                Click(content, "RemoveCardImageButton");
                return (refused, accepted, Removed: Shown(content, "RemoveCardImageButton"));
            });

            seen.refused.ShouldBe((true, false));
            seen.accepted.ShouldBeFalse();
            seen.Removed.ShouldBeFalse();
        }
        finally
        {
            await host.DisposeAsync();
        }
    }
}

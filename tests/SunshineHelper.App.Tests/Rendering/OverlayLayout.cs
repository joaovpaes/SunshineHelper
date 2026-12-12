using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>Opens a screen of the real overlay window with fixed data, laid out at the design size
/// (a panel 768 wide on a 1080 high screen, scale 1 whatever the screen of the machine), never shown.</summary>
internal static class OverlayLayout
{
    public static readonly string[] ScreenNames = ["Home", "Profiles", "Adjust", "Shortcuts", "Problem"];

    private static readonly Size _screen = new(1920, 1080);

    /// <summary>The overlay window on <paramref name="screenName"/>; its <c>PanelBorder</c> is the panel.</summary>
    public static OverlayWindow Open(string screenName, OverlayNowPlaying? nowPlaying = null)
    {
        // The overlay is always dark and always asks the app for its texts: put both in place, whatever ran before.
        Sta.UseTheme("Dark");
        Sta.UseTexts(longer: false);
        var window = new OverlayWindow();
        window.PanelHost.LayoutTransform = Transform.Identity;
        window.FooterHost.LayoutTransform = Transform.Identity;
        window.ConfirmLayer.LayoutTransform = Transform.Identity;
        window.PanelBorder.Width = 768;

        var view = new OverlayView("Streaming to Tablet", false, "Profile applied", OverlayNoteKind.Ok, false, "TV 4K", false, true, true, nowPlaying);
        window.Render(Model(screenName), view);

        var content = (FrameworkElement)window.Content;
        content.Measure(_screen);
        content.Arrange(new Rect(_screen));
        content.UpdateLayout();
        return window;
    }

    public static BitmapSource Draw(OverlayWindow window, int dpi)
    {
        var panel = window.PanelBorder;
        double scale = dpi / 96.0;
        var bitmap = new RenderTargetBitmap((int)(panel.ActualWidth * scale), (int)(panel.ActualHeight * scale), dpi, dpi, PixelFormats.Pbgra32);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(new VisualBrush(panel), null, new Rect(0, 0, panel.ActualWidth, panel.ActualHeight));
        }

        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    /// <summary>The rows the controller moves over: the cards marked as rows.</summary>
    public static IReadOnlyList<Border> Rows(OverlayWindow window) =>
        [.. window.PanelHost.Children.OfType<Border>().Where(b => b.Tag as string == OverlayWindow.RowTag)];

    private static OverlayModel Model(string screenName)
    {
        ClientProfile[] profiles = [Profile("tv-4k", "TV 4K", ProfileValueMode.Fixed), Profile("tablet", "Tablet", ProfileValueMode.FollowClient)];
        var model = new OverlayModel();
        model.Configure(
            new ProfilesModel(profiles, null, "tv-4k", "tv-4k"),
            new AdjustModel(ActiveEnvironment.FromProfile(profiles[0], null), profiles, null, [new Resolution(1920, 1080), new Resolution(3840, 2160)]));
        model.ConfigureShortcuts(new ShortcutsModel(ShortcutsSettings.FactoryDefaults));
        model.ConfigurePackage();
        model.ConfigureMarkProblem();

        (NavInput[] Presses, OverlayScreen Screen) path = screenName switch
        {
            "Home" => ([], OverlayScreen.Home),
            "Profiles" => ([NavInput.NextTab], OverlayScreen.Profiles),
            "Adjust" => ([NavInput.NextTab, NavInput.NextTab], OverlayScreen.Adjust),
            "Shortcuts" => ([NavInput.NextTab, NavInput.NextTab, NavInput.NextTab], OverlayScreen.Shortcuts),
            "Problem" => ([NavInput.NextTab, NavInput.NextTab, NavInput.NextTab, NavInput.NextTab], OverlayScreen.Problem),
            _ => throw new ArgumentOutOfRangeException(nameof(screenName), screenName, null),
        };
        foreach (var press in path.Presses)
        {
            model.Handle(press);
        }

        model.Screen.ShouldBe(path.Screen);
        return model;
    }

    private static ClientProfile Profile(string id, string name, ProfileValueMode mode) => new()
    {
        Id = id,
        Name = name,
        Display = new DisplayProfileSettings
        {
            Resolution = new ProfileValue<Resolution> { Mode = mode, FixedValue = new Resolution(3840, 2160) },
            Hdr = new ProfileValue<bool> { Mode = mode, FixedValue = true },
            FpsLimit = new ProfileValue<int> { Mode = mode, FixedValue = 60 },
        },
    };
}

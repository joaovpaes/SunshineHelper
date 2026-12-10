using System.Windows;
using System.Windows.Controls;
using SunshineHelper.App.Services;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>Opens a page of the real main window, laid out at the fixed test size (nothing is shown on screen).</summary>
internal static class PageLayout
{
    public static readonly string[] PageNames = ["Panel", "Profiles", "Devices", "Controller", "Shortcuts", "Log", "General"];

    public static readonly Size WindowSize = new(960, 600);

    public static FrameworkElement Open(AppHost host, IMainWindowEnvironment environment, string page, string theme = "Dark")
    {
        Sta.UseTheme(theme);
        var window = new MainWindow(host, environment);
        var content = (FrameworkElement)window.Content;
        var nav = (ListBox)content.FindName("NavList");
        nav.SelectedItem = nav.Items.Cast<ListBoxItem>().Single(i => (string)i.Tag == page);

        content.Measure(WindowSize);
        content.Arrange(new Rect(WindowSize));
        content.UpdateLayout();
        return content;
    }
}

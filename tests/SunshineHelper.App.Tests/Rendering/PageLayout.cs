using System.Windows;
using System.Windows.Controls;
using SunshineHelper.App.Services;
using SunshineHelper.Application.Session;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>Opens a page of the real main window, laid out at the fixed test size (nothing is shown on screen).</summary>
internal static class PageLayout
{
    public static readonly string[] PageNames = ["Panel", "Profiles", "Devices", "Controller", "Shortcuts", "Log", "General"];

    public static readonly Size WindowSize = new(1240, 800);

    public static FrameworkElement Open(AppHost host, IMainWindowEnvironment environment, string page, string theme = "Dark", SessionStatus? status = null)
    {
        Sta.UseTheme(theme);
        var window = new MainWindow(host, environment);
        var content = (FrameworkElement)window.Content;
        var nav = (ListBox)content.FindName("NavList");
        nav.SelectedItem = nav.Items.Cast<ListBoxItem>().Single(i => (string)i.Tag == page);

        // The window is never shown, so its own refresh does not run: the state is given here.
        window.ShowPanel(status ?? new SessionStatus(SessionStatusKind.Idle));

        content.Measure(WindowSize);
        content.Arrange(new Rect(WindowSize));
        content.UpdateLayout();
        return content;
    }
}

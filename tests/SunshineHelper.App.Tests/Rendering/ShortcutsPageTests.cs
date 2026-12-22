using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.Domain.Settings;
using Xunit;
using Button = System.Windows.Controls.Button;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>E18g: the rows of the Shortcuts screen open the editor, which holds what the prototype
/// does not draw on the row (move and delete).</summary>
[Collection(Sta.Collection)]
public sealed class ShortcutsPageTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sh-shortcuts-" + Guid.NewGuid().ToString("N"));

    public ShortcutsPageTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task A_row_opens_the_editor_with_the_moves_that_are_possible()
    {
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        try
        {
            var seen = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Shortcuts");
                var rows = ((Panel)content.FindName("ShortcutsList")).Children.OfType<Button>().ToList();
                var editor = (Border)content.FindName("ShortcutEditor");
                var before = editor.Visibility;
                rows[0].RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                return (rows.Count, before, editor.Visibility,
                    ((Button)content.FindName("ShortcutUpButton")).IsEnabled,
                    ((Button)content.FindName("ShortcutDownButton")).IsEnabled,
                    ((Button)content.FindName("ShortcutDeleteButton")).Visibility);
            });

            seen.ShouldBe((ShortcutsSettings.FactoryDefaults.Count, Visibility.Collapsed, Visibility.Visible,
                false, true, Visibility.Visible));
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task A_new_shortcut_has_nothing_to_move_or_delete()
    {
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        try
        {
            var seen = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Shortcuts");
                ((Button)content.FindName("AddShortcutButton")).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                return ((Panel)content.FindName("ShortcutEditActions")).Visibility;
            });

            seen.ShouldBe(Visibility.Collapsed);
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    /// <summary>E18w: the reference pictures draw the page with the editor closed, so the open one is checked by the rules.</summary>
    [Theory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public async Task The_open_editor_cuts_no_text_and_keeps_the_target_size(string theme)
    {
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        try
        {
            var (clipped, small) = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, new FakeMainWindowEnvironment(), "Shortcuts", theme);
                ((Panel)content.FindName("ShortcutsList")).Children.OfType<Button>().First()
                    .RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                content.UpdateLayout();
                var editor = (Border)content.FindName("ShortcutEditor");
                return (VisualRules.ClippedTexts(editor), VisualRules.SmallTargets(editor, VisualRules.MinimumTarget));
            });

            clipped.ShouldBeEmpty();
            small.ShouldBeEmpty();
        }
        finally
        {
            await host.DisposeAsync();
        }
    }
}

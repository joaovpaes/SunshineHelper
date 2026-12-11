using System.Windows.Controls;
using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>E18l: the Log screen as in the prototype: one chip per area and colored rows.</summary>
[Collection(Sta.Collection)]
public sealed class LogPageTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sh-log-" + Guid.NewGuid().ToString("N"));

    public LogPageTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task The_chips_list_the_areas_and_the_rows_show_every_line()
    {
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        try
        {
            var environment = new FakeMainWindowEnvironment();
            var seen = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, environment, "Log");
                var chips = (ListBox)content.FindName("LogAreaFilter");
                var rows = (ItemsControl)content.FindName("LogViewBox");
                return (
                    Chips: chips.Items.OfType<ListBoxItem>().Select(chip => chip.Tag as string).ToList(),
                    Rows: rows.Items.OfType<MainWindow.LogRow>().Select(row => (row.Level, row.Area)).ToList());
            });

            seen.Chips.ShouldBe([null, "overlay", "session"]);
            seen.Rows.ShouldBe([("INFO", "session"), ("WARN", "overlay"), ("INFO", "overlay")]);
            environment.Calls.ShouldBeEmpty("showing the page changes nothing");
        }
        finally
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task Choosing_an_area_keeps_only_its_lines()
    {
        var host = await AppHost.StartOfflineAsync(AppSettings.CreateDefault(), _folder);
        try
        {
            var environment = new FakeMainWindowEnvironment();
            var kinds = Sta.Run(() =>
            {
                var content = PageLayout.Open(host, environment, "Log");
                var chips = (ListBox)content.FindName("LogAreaFilter");
                chips.SelectedItem = chips.Items.OfType<ListBoxItem>().Single(chip => chip.Tag as string == "overlay");
                var rows = (ItemsControl)content.FindName("LogViewBox");
                return rows.Items.OfType<MainWindow.LogRow>().Select(row => row.Kind).ToList();
            });

            kinds.ShouldBe([LogEntryLevel.Warning, LogEntryLevel.Info]);
        }
        finally
        {
            await host.DisposeAsync();
        }
    }
}

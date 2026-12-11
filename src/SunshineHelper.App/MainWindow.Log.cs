using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Infrastructure.Diagnostics;

namespace SunshineHelper.App;

/// <summary>The Log screen: the end of the app's own log (app.log), read-only, as colored rows
/// with one chip per area to filter. It only reads the file; nothing is changed.</summary>
public partial class MainWindow
{
    /// <summary>How many lines of the end of app.log the screen shows.</summary>
    private const int LogViewLineLimit = 500;

    /// <summary>How many area chips the screen offers besides "All".</summary>
    private const int LogAreaChipLimit = 8;

    private string? _logViewShown;
    private IReadOnlyList<string> _logViewLines = [];
    private bool _syncingLogChips;

    /// <summary>One row of the list: the line split in four, plus its level for the color.</summary>
    internal sealed record LogRow(string Time, string Level, string Area, string Message, LogEntryLevel Kind)
    {
        internal static LogRow From(string line)
        {
            var entry = LogEntry.Parse(line);
            string level = entry.Level switch
            {
                LogEntryLevel.Info => "INFO",
                LogEntryLevel.Warning => "WARN",
                LogEntryLevel.Error => "ERROR",
                _ => string.Empty,
            };
            return new LogRow(entry.Time, level, entry.Area, entry.Message, entry.Level);
        }
    }

    private void LoadLogView(bool force)
    {
        var lines = _environment.ReadLogLines(LogViewLineLimit);
        if (lines is null)
        {
            SyncLogAreaChips([]);
            _logViewLines = [];
            _logViewShown = null;
            LogViewBox.ItemsSource = new[] { new LogRow(string.Empty, string.Empty, string.Empty, Text("LogView.Unavailable"), LogEntryLevel.Other) };
            return;
        }

        SyncLogAreaChips(LogEntry.Areas(lines, LogAreaChipLimit));
        var shown = LogEntry.FilterByArea(lines, SelectedLogArea());
        string key = LogViewFilter.Join(shown);

        if (!force && string.Equals(key, _logViewShown, StringComparison.Ordinal))
        {
            return;
        }

        // Keep the reading position unless the user was already at the end.
        bool atEnd = force || LogViewScroll.VerticalOffset + LogViewScroll.ViewportHeight >= LogViewScroll.ExtentHeight - 1;
        _logViewShown = key;
        _logViewLines = shown;
        LogViewBox.ItemsSource = shown.Select(LogRow.From).ToList();
        if (atEnd)
        {
            LogViewScroll.UpdateLayout();
            LogViewScroll.ScrollToEnd();
        }
    }

    /// <summary>The area chosen in the chips; null is "All".</summary>
    private string? SelectedLogArea() => (LogAreaFilter.SelectedItem as ListBoxItem)?.Tag as string;

    /// <summary>Rebuilds the chips when the areas in the file change, keeping the chosen one.</summary>
    private void SyncLogAreaChips(IReadOnlyList<string> areas)
    {
        string? chosen = SelectedLogArea();
        var names = areas.Where(area => area.Length > 0).ToList();
        if (chosen is not null && !names.Contains(chosen, StringComparer.Ordinal))
        {
            names.Add(chosen);
        }

        names.Sort(StringComparer.Ordinal);
        var current = LogAreaFilter.Items.OfType<ListBoxItem>().Skip(1).Select(item => (string)item.Tag).ToList();
        if (LogAreaFilter.Items.Count > 0 && current.SequenceEqual(names, StringComparer.Ordinal))
        {
            return;
        }

        _syncingLogChips = true;
        try
        {
            LogAreaFilter.Items.Clear();
            var all = new ListBoxItem { Tag = null };
            all.SetResourceReference(ContentControl.ContentProperty, "Log.Filter.All");
            LogAreaFilter.Items.Add(all);
            ListBoxItem selected = all;
            foreach (string name in names)
            {
                var chip = new ListBoxItem { Content = name, Tag = name };
                LogAreaFilter.Items.Add(chip);
                if (string.Equals(name, chosen, StringComparison.Ordinal))
                {
                    selected = chip;
                }
            }

            LogAreaFilter.SelectedItem = selected;
        }
        finally
        {
            _syncingLogChips = false;
        }
    }

    /// <summary>Called by the one-second timer: new lines show up by themselves.</summary>
    private void RefreshLogViewIfVisible()
    {
        if (IsVisible && LogCard.Visibility == Visibility.Visible)
        {
            LoadLogView(force: false);
        }
    }

    private void OnLogFilterChanged(object sender, RoutedEventArgs e)
    {
        if (!_syncingLogChips)
        {
            LoadLogView(force: true);
        }
    }

    private void OnLogCopy(object sender, RoutedEventArgs e)
    {
        if (_logViewLines.Count == 0)
        {
            return;
        }

        try
        {
            System.Windows.Clipboard.SetText(LogViewFilter.Join(_logViewLines));
            LogViewMessage.Text = Text("LogView.Copied");
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            // Another program is holding the clipboard.
            LogViewMessage.Text = Text("LogView.CopyFailed");
        }
    }

    private void OnLogOpenFolder(object sender, RoutedEventArgs e)
    {
        string? folder = Path.GetDirectoryName(FileDiagnosticLog.DefaultPath);
        if (folder is null || !Directory.Exists(folder))
        {
            LogViewMessage.Text = Text("LogView.NoFolder");
            return;
        }

        Process.Start(new ProcessStartInfo { FileName = folder, UseShellExecute = true })?.Dispose();
    }
}

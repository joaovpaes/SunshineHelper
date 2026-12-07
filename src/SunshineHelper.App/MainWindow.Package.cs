using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using SunshineHelper.App.Services;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Overlay;
using SunshineHelper.Domain.Diagnostics;

namespace SunshineHelper.App;

/// <summary>The diagnostic package on the Log screen (ADR 0038): makes it on request (here or
/// from the tray), then
/// shows what was hidden, so the user reads it before sharing. Nothing is sent anywhere.</summary>
public partial class MainWindow
{
    private string? _packagePath;

    /// <summary>The tray's entry: shows the Log screen and makes the package of the last session
    /// there, so what was hidden is on screen.</summary>
    internal void CreatePackageFromTray()
    {
        NavList.SelectedItem = NavList.Items.OfType<ListBoxItem>().First(item => item.Tag is "Log");
        if (!PackageButton.IsEnabled)
        {
            // One is already being made.
            return;
        }

        PackageWindowBox.SelectedIndex = 0;
        _ = CreatePackageAsync(null, "tray");
    }

    /// <summary>Puts a package on the Log screen, with what was hidden in it.</summary>
    internal void ShowPackage(CreatedPackage package)
    {
        _packagePath = package.Path;
        PackageMessage.Text = string.Format(CultureInfo.CurrentCulture, Text("Package.Saved"), package.Path);
        PackageHiddenText.Text = DescribeHidden(package.Hidden);
        PackageResult.Visibility = Visibility.Visible;
    }

    private void OnCreatePackage(object sender, RoutedEventArgs e) => _host.Fire(OnCreatePackageAsync(sender, e), "ui", "OnCreatePackage");


    private async Task OnCreatePackageAsync(object sender, RoutedEventArgs e)
    {
        string tag = (PackageWindowBox.SelectedItem as ComboBoxItem)?.Tag as string ?? string.Empty;
        int? hours = int.TryParse(tag, NumberStyles.None, CultureInfo.InvariantCulture, out int value) ? value : null;
        await CreatePackageAsync(hours, "Log screen");
    }

    /// <summary>Never throws: it runs from event handlers.</summary>
    private async Task CreatePackageAsync(int? hours, string trigger)
    {
        PackageButton.IsEnabled = false;
        PackageResult.Visibility = Visibility.Collapsed;
        PackageMessage.Text = Text("Package.Working");
        try
        {
            // Event logs and the other programs' files take a while: off the window's thread.
            var package = await Task.Run(() => DiagnosticPackageCreator.CreateAsync(hours, trigger, CancellationToken.None));
            ShowPackage(package);
            PackageResult.BringIntoView();
            _host.Log(DiagnosticLevel.Info, "diagnostics", string.Create(CultureInfo.InvariantCulture, $"package made from the {trigger}; {package.Hidden.Total} items hidden"));
        }
        catch (Exception ex)
        {
            // An event handler must never throw: it would close the app.
            PackageMessage.Text = string.Format(CultureInfo.CurrentCulture, Text("Package.Failed"), ex.Message);
            _host.Log(DiagnosticLevel.Warning, "diagnostics", "package from the " + trigger + " failed: " + ex.GetType().Name);
        }
        finally
        {
            PackageButton.IsEnabled = true;
        }
    }

    private string DescribeHidden(HiddenCounts hidden)
    {
        if (hidden.Total == 0)
        {
            return Text("Package.Hidden.None");
        }

        (string Key, int Count)[] kinds =
        [
            ("Package.Hidden.Ips", hidden.Ips),
            ("Package.Hidden.Macs", hidden.Macs),
            ("Package.Hidden.Secrets", hidden.Secrets),
            ("Package.Hidden.Emails", hidden.Emails),
            ("Package.Hidden.Users", hidden.Users),
            ("Package.Hidden.Machines", hidden.Machines),
            ("Package.Hidden.SteamIds", hidden.SteamIds),
        ];
        var lines = kinds.Where(kind => kind.Count > 0)
            .Select(kind => string.Create(CultureInfo.CurrentCulture, $"• {Text(kind.Key)}: {kind.Count}"));
        return Text("Package.Hidden.Title") + Environment.NewLine + string.Join(Environment.NewLine, lines);
    }

    private void OnOpenPackage(object sender, RoutedEventArgs e) => OpenPackageItem(_packagePath);

    private void OnOpenPackageFolder(object sender, RoutedEventArgs e) => OpenPackageItem(Path.GetDirectoryName(_packagePath));

    private void OpenPackageItem(string? path)
    {
        if (path is null || (!File.Exists(path) && !Directory.Exists(path)))
        {
            PackageMessage.Text = Text("Package.Missing");
            return;
        }

        try
        {
            // A .md file may have no program of its own: Notepad is always there.
            var start = File.Exists(path)
                ? new ProcessStartInfo("notepad.exe", "\"" + path + "\"")
                : new ProcessStartInfo { FileName = path, UseShellExecute = true };
            Process.Start(start)?.Dispose();
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            PackageMessage.Text = string.Format(CultureInfo.CurrentCulture, Text("Package.Failed"), ex.Message);
        }
    }
}

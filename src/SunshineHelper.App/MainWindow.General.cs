using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using SunshineHelper.Domain.Localization;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.App;

/// <summary>The General screen: starting with Windows, language, theme, the guide, where Sunshine's log is, the launcher and the
/// report.</summary>
public partial class MainWindow
{
    private void LoadGeneral()
    {
        // Filling the controls must not count as the user changing them.
        _loadingGeneral = true;
        var current = _host.Settings.Current;
        LanguageBox.SelectedIndex = current.Language switch
        {
            LanguageResolver.Portuguese => 1,
            LanguageResolver.English => 2,
            _ => 0,
        };
        ThemeBox.SelectedIndex = current.Theme switch
        {
            ThemeResolver.Light => 1,
            ThemeResolver.Dark => 2,
            _ => 0,
        };
        StartWithWindowsBox.IsChecked = SafeStartupEnabled();
        LogPathBox.Text = current.SunshineLogPath ?? string.Empty;
        LauncherNamesBox.Text = string.Join(Environment.NewLine, current.Launcher.ProcessNames);
        LauncherDelayBox.Text = current.Timing.LauncherDelayMs.ToString(CultureInfo.InvariantCulture);
        FillCloseGame(current);
        RefreshElevatedClose();
        FillPlaynite(current);
        FillFeatures();
        AppVersionText.Text = string.Format(CultureInfo.CurrentCulture, Text("General.About.Version"), _environment.AppVersion);
        GeneralMessage.Text = string.Empty;
        _loadingGeneral = false;
    }

    private bool SafeStartupEnabled()
    {
        try
        {
            return _environment.IsStartupEnabled();
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            return false;
        }
    }

    private void OnStartWithWindowsChanged(object sender, RoutedEventArgs e)
    {
        if (_loadingGeneral)
        {
            return;
        }

        bool wanted = StartWithWindowsBox.IsChecked == true;
        string? exePath = Environment.ProcessPath;
        try
        {
            if (wanted)
            {
                _environment.EnableStartup(exePath ?? throw new InvalidOperationException("the path of the app is unknown"));
            }
            else
            {
                _environment.DisableStartup();
            }

            GeneralMessage.Text = Text(wanted ? "General.Startup.On" : "General.Startup.Off");
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException or InvalidOperationException)
        {
            // Put the box back to what is really in the registry.
            _loadingGeneral = true;
            StartWithWindowsBox.IsChecked = !wanted;
            _loadingGeneral = false;
            GeneralMessage.Text = wanted && exePath is null ? Text("General.Startup.NoPath") : Failed("General.Startup.Failed", ex);
        }
    }

    private void OnLanguageChanged(object sender, SelectionChangedEventArgs e) => _host.Fire(OnLanguageChangedAsync(sender, e), "ui", "OnLanguageChanged");

    private async Task OnLanguageChangedAsync(object sender, SelectionChangedEventArgs e)
    {
        if (_loadingGeneral || LanguageBox.SelectedItem is not ListBoxItem { Tag: string tag })
        {
            return;
        }

        string? language = tag.Length == 0 ? null : tag;
        if (await TrySaveAsync(settings => settings with { Language = language }))
        {
            ((App)System.Windows.Application.Current).ApplyLanguage(language);
            GeneralMessage.Text = string.Empty;
        }
    }

    private void OnThemeChanged(object sender, SelectionChangedEventArgs e) => _host.Fire(OnThemeChangedAsync(), "ui", "OnThemeChanged");

    private async Task OnThemeChangedAsync()
    {
        if (_loadingGeneral || ThemeBox.SelectedItem is not ListBoxItem { Tag: string tag })
        {
            return;
        }

        string? theme = tag.Length == 0 ? null : tag;
        if (await TrySaveAsync(settings => settings with { Theme = theme }))
        {
            ((App)System.Windows.Application.Current).ApplyTheme(theme);
            GeneralMessage.Text = string.Empty;
        }
    }

    private void OnOpenGuide(object sender, RoutedEventArgs e)
    {
        try
        {
            _environment.OpenLink(TuningGuide);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            GeneralMessage.Text = string.Format(CultureInfo.CurrentCulture, Text("General.Tuning.OpenFailed"), TuningGuide);
        }
    }

    private void OnBrowseLog(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "sunshine.log|*.log|*.*|*.*",
            CheckFileExists = false,
        };

        if (dialog.ShowDialog(this) == true)
        {
            LogPathBox.Text = dialog.FileName;
        }
    }

    private void OnSaveLogPath(object sender, RoutedEventArgs e) => _host.Fire(OnSaveLogPathAsync(sender, e), "ui", "OnSaveLogPath");

    private async Task OnSaveLogPathAsync(object sender, RoutedEventArgs e)
    {
        var check = LogPathRule.Check(LogPathBox.Text);
        if (!check.IsValid)
        {
            GeneralMessage.Text = Text("General.PathInvalid");
            return;
        }

        if (await TrySaveAsync(settings => settings with { SunshineLogPath = check.Path }))
        {
            LogPathBox.Text = check.Path ?? string.Empty;
            GeneralMessage.Text = Text(check.Path is null ? "General.SavedOff" : "General.Saved");
        }
    }

    private void OnSaveLauncher(object sender, RoutedEventArgs e) => _host.Fire(OnSaveLauncherAsync(sender, e), "ui", "OnSaveLauncher");

    private async Task OnSaveLauncherAsync(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(LauncherDelayBox.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int delayMs)
            || delayMs > LauncherSettings.MaxDelayMs)
        {
            GeneralMessage.Text = Text("General.Launcher.DelayInvalid");
            return;
        }

        var names = LauncherSettings.ParseNames(LauncherNamesBox.Text);
        bool saved = await TrySaveAsync(settings => settings with
        {
            Launcher = settings.Launcher with { ProcessNames = names },
            Timing = settings.Timing with { LauncherDelayMs = delayMs },
        });

        if (saved)
        {
            LauncherNamesBox.Text = string.Join(Environment.NewLine, names);
            FillCloseGameWarning();
            GeneralMessage.Text = Text("General.Launcher.Saved");
        }
    }

    private void OnGenerateReport(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "*.txt|*.txt",
            DefaultExt = ".txt",
            FileName = string.Create(CultureInfo.InvariantCulture, $"sunshinehelper-diagnostic-{DateTime.Now:yyyyMMdd-HHmmss}.txt"),
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            string report = _host.BuildDiagnosticReport(ReportDescriptionBox.Text);
            File.WriteAllText(dialog.FileName, report, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            GeneralMessage.Text = string.Format(CultureInfo.CurrentCulture, Text("General.Report.Saved"), dialog.FileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GeneralMessage.Text = Failed("General.Report.Failed", ex);
        }
    }
}

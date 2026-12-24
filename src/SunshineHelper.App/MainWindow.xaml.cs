using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using SunshineHelper.App.Services;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Localization;
using SunshineHelper.Domain.Monitoring;
using SunshineHelper.Domain.Settings;

namespace SunshineHelper.App;

public partial class MainWindow : Window
{
    private readonly AppHost _host;
    private readonly IMainWindowEnvironment _environment;
    private int _elevatedCloseCheck;
    private readonly DispatcherTimer _statusTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private bool _refreshing;
    private bool _loadingGeneral;
    private bool _restoringNav;

    internal MainWindow(AppHost host, IMainWindowEnvironment? environment = null)
    {
        _host = host;
        _environment = environment ?? new WindowsMainWindowEnvironment();
        InitializeComponent();

        // A small or heavily scaled screen: the window never opens larger than what is free.
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        FootVersionText.Text = "v" + _environment.AppVersion;

        _statusTimer.Tick += (_, _) => _host.Fire(RefreshPanelAsync(), "ui", "RefreshPanel");
        _statusTimer.Tick += (_, _) => RefreshDevicesIfVisible();
        _statusTimer.Tick += (_, _) => RefreshLogViewIfVisible();
        _statusTimer.Start();
        _controllerTimer.Tick += (_, _) => OnControllerTick();
        BuildControllerPanels();
        _profileRecordTimer.Tick += (_, _) => OnProfileRecordTick();
        BuildProfileCombos();
        _host.Settings.Changed += settings => _host.Fire(Dispatcher.InvokeAsync(() => OnSettingsPublished(settings)).Task, "ui", "OnSettingsPublished");

        // Not set in XAML: SelectionChanged would fire before PageTitle exists.
        NavList.SelectedIndex = 0;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        // The app lives in the tray: the X only hides the window. Exit is in the tray menu.
        if (System.Windows.Application.Current is App { IsExiting: false })
        {
            e.Cancel = true;
            Hide();
        }

        base.OnClosing(e);
    }

    private void OnNavSelectionChanged(object sender, SelectionChangedEventArgs e) => _host.Fire(OnNavSelectionChangedAsync(sender, e), "ui", "OnNavSelectionChanged");


    private async Task OnNavSelectionChangedAsync(object sender, SelectionChangedEventArgs e)
    {
        if (_restoringNav || NavList.SelectedItem is not ListBoxItem { Tag: string page } chosen)
        {
            return;
        }

        // Leaving the profile editor with edits not saved asks first: the menu stays on Profiles
        // meanwhile, without reloading what is on screen.
        if (page != "Profiles" && ProfilesCard.Visibility == Visibility.Visible && HasUnsavedProfileEdits)
        {
            _restoringNav = true;
            NavList.SelectedItem = NavProfiles;
            _restoringNav = false;
            if (await MayLeaveEditorAsync())
            {
                ShowProfilesView(editing: false);
                NavList.SelectedItem = chosen;
            }

            return;
        }

        // SetResourceReference, not a copied string: the text keeps following the language
        // if it is switched while the window is open.
        PageTitle.SetResourceReference(TextBlock.TextProperty, $"Page.{page}.Title");
        PageDescription.SetResourceReference(TextBlock.TextProperty, $"Page.{page}.Description");

        PageHeader.Visibility = Visibility.Visible;
        bool isPanel = page == "Panel";
        PanelCard.Visibility = isPanel ? Visibility.Visible : Visibility.Collapsed;
        bool isGeneral = page == "General";
        GeneralCard.Visibility = isGeneral ? Visibility.Visible : Visibility.Collapsed;
        bool isProfiles = page == "Profiles";
        ProfilesCard.Visibility = isProfiles ? Visibility.Visible : Visibility.Collapsed;
        bool isDevices = page == "Devices";
        DevicesCard.Visibility = isDevices ? Visibility.Visible : Visibility.Collapsed;
        bool isLog = page == "Log";
        LogCard.Visibility = isLog ? Visibility.Visible : Visibility.Collapsed;
        bool isController = page == "Controller";
        ControllerCard.Visibility = isController ? Visibility.Visible : Visibility.Collapsed;
        bool isShortcuts = page == "Shortcuts";
        ShortcutsCard.Visibility = isShortcuts ? Visibility.Visible : Visibility.Collapsed;
        NotReadyCard.Visibility = isPanel || isGeneral || isProfiles || isDevices || isLog || isController || isShortcuts ? Visibility.Collapsed : Visibility.Visible;

        // The controller is read only while this screen is on (and a combo is being recorded or tried).
        NewProfileButton.Visibility = isProfiles && !IsEditingProfile ? Visibility.Visible : Visibility.Collapsed;
        PackageButton.Visibility = isLog ? Visibility.Visible : Visibility.Collapsed;
        AddShortcutButton.Visibility = isShortcuts ? Visibility.Visible : Visibility.Collapsed;

        if (isController)
        {
            StartControllerScreen();
        }
        else
        {
            StopControllerScreen();
        }

        if (!isProfiles)
        {
            CancelProfileRecording();
        }

        if (isShortcuts)
        {
            LoadShortcuts();
        }
        else
        {
            _recordingShortcutKey = false;
        }

        if (isLog)
        {
            LogViewMessage.Text = string.Empty;
            LoadLogView(force: true);
        }

        if (isDevices)
        {
            DevicesMessage.Text = string.Empty;
            LoadDevices(force: true);
        }

        if (isProfiles)
        {
            LoadProfiles(selectId: null);
            ShowProfilesView(editing: false);
        }

        if (isGeneral)
        {
            LoadGeneral();
        }

        if (isPanel)
        {
            await RefreshPanelAsync();
        }
    }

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

    /// <summary>The tuning guide (ADR 0052): the app does not set up games, the guide says what is up to the user.</summary>
    internal static readonly Uri TuningGuide = new("https://github.com/joaovpaes/SunshineHelper/blob/main/docs/ajuste-por-jogo.md");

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

    /// <summary>Puts the close-game options on screen. Callers already have
    /// <see cref="_loadingGeneral"/> set, so this does not count as the user changing them.</summary>
    private void FillCloseGame(AppSettings current)
    {
        var closeGame = current.Controller.CloseGame;
        CloseGameBox.IsChecked = closeGame.Enabled;
        CloseGameReturnBox.IsChecked = closeGame.ReturnToLauncher;
        CloseGameForceBox.IsChecked = closeGame.ForceWithoutConfirm;
        CloseGameWarning.Text = closeGame.Enabled && current.Launcher.ProcessNames.Count == 0
            ? Text("General.CloseGame.NoLauncher")
            : string.Empty;
    }

    private void FillCloseGameWarning()
    {
        var current = _host.Settings.Current;
        CloseGameWarning.Text = current.Controller.CloseGame.Enabled && current.Launcher.ProcessNames.Count == 0
            ? Text("General.CloseGame.NoLauncher")
            : string.Empty;
    }

    private void OnCloseGameChanged(object sender, RoutedEventArgs e) => _host.Fire(OnCloseGameChangedAsync(sender, e), "ui", "OnCloseGameChanged");


    private async Task OnCloseGameChangedAsync(object sender, RoutedEventArgs e)
    {
        if (_loadingGeneral)
        {
            return;
        }

        bool enabled = CloseGameBox.IsChecked == true;
        bool returnToLauncher = CloseGameReturnBox.IsChecked == true;
        bool force = CloseGameForceBox.IsChecked == true;

        bool saved = await TrySaveAsync(settings => settings with
        {
            Controller = settings.Controller with
            {
                CloseGame = settings.Controller.CloseGame with
                {
                    Enabled = enabled,
                    ReturnToLauncher = returnToLauncher,
                    ForceWithoutConfirm = force,
                },
            },
        });

        // On a failed save the boxes go back to what is really stored.
        _loadingGeneral = true;
        FillCloseGame(_host.Settings.Current);
        _loadingGeneral = false;

        if (saved)
        {
            GeneralMessage.Text = Text(enabled ? "General.CloseGame.On" : "General.CloseGame.Off");
        }
    }

    /// <summary>Shows where the permission to close administrator games stands
    /// (docs/adr/0017-fechar-jogo-de-administrador.md). Looking takes a moment (it asks the Task
    /// Scheduler), so the buttons stay off until the answer is in.</summary>
    private void RefreshElevatedClose() => _host.Fire(RefreshElevatedCloseAsync(), "ui", "RefreshElevatedClose");

    private async Task RefreshElevatedCloseAsync()
    {
        // Two checks can overlap (opening the screen, then right after allowing); only the last
        // one may touch the screen, or the buttons could end up showing an older answer.
        int check = ++_elevatedCloseCheck;
        ElevatedCloseAllowButton.IsEnabled = false;
        ElevatedCloseRemoveButton.IsEnabled = false;
        ElevatedCloseStatus.Text = Text("General.CloseGame.Admin.Checking");
        try
        {
            ElevatedCloseSetupState state = await _environment.GetElevatedCloseStateAsync(CancellationToken.None);
            if (check != _elevatedCloseCheck)
            {
                return;
            }

            ElevatedCloseStatus.Text = Text("General.CloseGame.Admin." + state.ToString());
            bool broken = state is ElevatedCloseSetupState.NeedsReinstall or ElevatedCloseSetupState.Removed;
            ElevatedCloseAllowButton.Content = Text(state switch
            {
                ElevatedCloseSetupState.Outdated => "General.CloseGame.Admin.Update",
                _ when broken => "General.CloseGame.Admin.Reinstall",
                _ => "General.CloseGame.Admin.Allow",
            });
            ElevatedCloseAllowButton.IsEnabled = broken || state is ElevatedCloseSetupState.NotAllowed or ElevatedCloseSetupState.Outdated;
            ElevatedCloseRemoveButton.IsEnabled = broken || state is ElevatedCloseSetupState.Allowed or ElevatedCloseSetupState.Outdated;
        }
        catch (Exception ex)
        {
            // An event handler must never throw: it would close the app.
            if (check == _elevatedCloseCheck)
            {
                ElevatedCloseStatus.Text = Failed("General.CloseGame.Admin.CheckFailed", ex);
            }
        }
    }

    private void OnAllowElevatedClose(object sender, RoutedEventArgs e) => _host.Fire(RunElevatedCloseSetupAsync(install: true), "ui", "OnAllowElevatedClose");
    private void OnRemoveElevatedClose(object sender, RoutedEventArgs e) => _host.Fire(RunElevatedCloseSetupAsync(install: false), "ui", "OnRemoveElevatedClose");
    /// <summary>Starts the auxiliary through UAC to allow or remove; the app itself stays without
    /// administrator. Failures are shown on screen, never thrown out of the click handler.</summary>
    private async Task RunElevatedCloseSetupAsync(bool install)
    {
        ElevatedCloseAllowButton.IsEnabled = false;
        ElevatedCloseRemoveButton.IsEnabled = false;
        try
        {
            ElevatedCloseSetupResult result = install
                ? await _environment.InstallElevatedCloseAsync(CancellationToken.None)
                : await _environment.UninstallElevatedCloseAsync(CancellationToken.None);
            if (result.Outcome == ElevatedCloseSetupOutcome.Failed)
            {
                _host.Log(DiagnosticLevel.Warning, "ui", "administrator games setup failed: " + (result.ExitCode?.ToString() ?? "did not start"));
            }

            GeneralMessage.Text = result.Outcome switch
            {
                ElevatedCloseSetupOutcome.Done => Text(install ? "General.CloseGame.Admin.Done.Allowed" : "General.CloseGame.Admin.Done.Removed"),
                ElevatedCloseSetupOutcome.Canceled => Text("General.CloseGame.Admin.Canceled"),
                _ => Text("General.CloseGame.Admin.Failed"),
            };
        }
        catch (Exception ex)
        {
            // An event handler must never throw: it would close the app.
            GeneralMessage.Text = Failed("General.CloseGame.Admin.Error", ex);
        }

        RefreshElevatedClose();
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

    /// <summary>Saves through the host; a disk problem is shown on screen, never thrown
    /// out of an event handler (which would close the app).</summary>
    private async Task<bool> TrySaveAsync(Func<AppSettings, AppSettings> change)
    {
        try
        {
            await _host.UpdateSettingsAsync(change, CancellationToken.None);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            GeneralMessage.Text = Failed("General.SaveFailed", ex);
            return false;
        }
    }

    private async Task RefreshPanelAsync()
    {
        // A slow disk must not stack up ticks, and a hidden window has nobody to show it to.
        if (_refreshing || !IsVisible)
        {
            return;
        }

        _refreshing = true;
        try
        {
            ShowPanel(await _host.Status.ReadAsync(CancellationToken.None));
        }
        finally
        {
            _refreshing = false;
        }
    }

    /// <summary>Puts a session status on the dashboard. Apart from the reading, so the L2 pictures can show any state.</summary>
    internal void ShowPanel(SessionStatus status)
    {
        var (chipText, dotBrush) = status.Kind switch
        {
            SessionStatusKind.Active => ("Panel.Chip.Active", "Brush.Info"),
            SessionStatusKind.NeedsAttention => ("Panel.Chip.NeedsAttention", "Brush.Warn"),
            _ => ("Panel.Chip.Idle", "Brush.TextMute"),
        };
        // The foot of the menu says the same on every page; idle reads as "ready".
        bool idle = chipText == "Panel.Chip.Idle";
        FootStatusText.SetResourceReference(TextBlock.TextProperty, idle ? "Nav.Foot.Ready" : chipText);
        FootDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, idle ? "Brush.Ok" : dotBrush);

        bool active = status.Kind == SessionStatusKind.Active;
        StatusChipText.Text = Text(active ? "Panel.Chip.Streaming" : chipText);
        StatusDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, dotBrush);
        HeroCard.SetResourceReference(Border.BackgroundProperty, active ? "Brush.AccentTint" : "Brush.Surface");

        string? shownProfile = status.Active?.ProfileId ?? status.ProfileId;
        StatusText.Text = status.Kind switch
        {
            SessionStatusKind.Active => string.IsNullOrEmpty(status.ClientName) ? Text("Panel.Chip.Streaming") : status.ClientName,
            SessionStatusKind.NeedsAttention => Text("Panel.Status.NeedsAttention"),
            _ => Text("Panel.Hero.Idle"),
        };
        List<string> detail = [];
        if (active)
        {
            if (Formatted("Panel.Profile", shownProfile) is { Length: > 0 } profileLine)
            {
                detail.Add(profileLine);
            }

            if (status.Since is { } since)
            {
                detail.Add(string.Format(CultureInfo.CurrentCulture, Text("Panel.Hero.Since"), since.ToLocalTime()));
            }
        }
        else if (status.Kind == SessionStatusKind.Idle)
        {
            detail.Add(Text("Panel.Hero.Idle.Detail"));
        }

        ShowOrHide(HeroDetail, HeroDetail, string.Join(" · ", detail));
        HeroActions.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
        ShowBlocks(status);
        ShowOrHide(NotAppliedCallout, NotAppliedText, status.NotAppliedModules.Count == 0
            ? string.Empty
            : string.Format(
                CultureInfo.CurrentCulture,
                Text("Panel.NotApplied"),
                string.Join(", ", status.NotAppliedModules.Select(id => Text("Module." + id)))));
        ShowOrHide(RtssClosedCallout, RtssClosedText, status.Kind == SessionStatusKind.Active
            && ProfileUsesFps(shownProfile)
            && !_environment.IsRtssRunning()
                ? Text("Panel.RtssClosed")
                : string.Empty);
        LogText.Text = Text(_host.LogMonitorRunning ? "Panel.Log.On" : "Panel.Log.Off");
        if (_host.LogLevel == LogLevelVerdict.Insufficient)
        {
            LogText.Text += " " + Text("Panel.Log.LowLevel");
        }

        ShowOrHide(ProblemsCallout, ProblemsText, PanelProblems());
    }

    /// <summary>The four blocks: what is in effect now. Before a stream they show a dash.</summary>
    private void ShowBlocks(SessionStatus status)
    {
        var effect = status.Kind == SessionStatusKind.Active ? status.Active?.Environment : null;
        if (effect is null)
        {
            string dash = Text("Panel.Value.None");
            string idle = Text("Panel.Note.Idle");
            (ResolutionValue.Text, ResolutionNote.Text) = (dash, idle);
            (HdrValue.Text, HdrNote.Text) = (dash, idle);
            (FpsValue.Text, FpsNote.Text) = (dash, idle);
            (PlayniteValue.Text, PlayniteNote.Text) = (dash, idle);
            return;
        }

        (ResolutionValue.Text, ResolutionNote.Text) = effect.Resolution is { } size
            ? ($"{size.Width} × {size.Height}", Text("Panel.Note.Profile"))
            : (Text("Panel.Value.Unchanged"), Text("Panel.Note.Untouched"));
        (HdrValue.Text, HdrNote.Text) = effect.Hdr is { } hdr
            ? (Text(hdr ? "Panel.Value.On" : "Panel.Value.Off"), Text("Panel.Note.Back"))
            : (Text("Panel.Value.Unchanged"), Text("Panel.Note.Untouched"));
        (FpsValue.Text, FpsNote.Text) = effect.FpsLimit is { } fps
            ? (string.Format(CultureInfo.CurrentCulture, Text("Panel.Value.Fps"), fps), Text("Panel.Note.Rtss"))
            : (Text("Panel.Value.NoLimit"), Text("Panel.Note.Untouched"));
        (PlayniteValue.Text, PlayniteNote.Text) = _host.Settings.Current.Features.IsEnabled(FeatureCatalog.MutePlayniteDuringGameKey)
            ? (Text("Panel.Value.Muted"), Text("Panel.Note.Music"))
            : (Text("Panel.Value.Unchanged"), Text("Panel.Note.Untouched"));
    }

    private void OnOpenOverlay(object sender, RoutedEventArgs e) => _host.RequestOverlay();

    private void OnRestoreNow(object sender, RoutedEventArgs e) =>
        _host.Fire(_host.RestoreNowAsync(CancellationToken.None), "ui", "panel restore now");

    /// <summary>Sets a text and hides its place on the screen while there is nothing to say.</summary>
    private static void ShowOrHide(UIElement place, TextBlock block, string text)
    {
        block.Text = text;
        place.Visibility = text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>A missing Trigger first (it keeps streams from opening), then what went wrong
    /// at startup.</summary>
    private string PanelProblems()
    {
        List<string> blocks = [];
        var missing = _host.MissingTrigger.Missing;
        if (missing.Count > 0)
        {
            blocks.Add(Formatted("Panel.TriggerMissing", string.Join(", ", missing)));
        }

        string gamepad = GamepadProblems(_host.VirtualGamepad.Current.Problems);
        if (gamepad.Length > 0)
        {
            blocks.Add(gamepad);
        }

        List<string> problems = [.. _host.SettingsNotices.Concat(_host.RestoreNotices).Select(notice => notice.Render(Text))];
        if (problems.Count > 0)
        {
            blocks.Add($"{Text("Panel.Problems")}\n{string.Join('\n', problems)}");
        }

        return string.Join("\n\n", blocks);
    }

    /// <summary>CT1 (ADR 0042): what is wrong with the controller Sunshine creates, one sentence
    /// per problem, then what to do. Empty when nothing is wrong or nothing could be read.</summary>
    private string GamepadProblems(VirtualGamepadProblems problems)
    {
        if (problems == VirtualGamepadProblems.None)
        {
            return string.Empty;
        }

        List<string> lines = [Text("Panel.Gamepad.Title")];
        if (problems.HasFlag(VirtualGamepadProblems.DriverMissing))
        {
            lines.Add(Text("Panel.Gamepad.DriverMissing"));
        }

        if (problems.HasFlag(VirtualGamepadProblems.DriverOptionNotViGEm))
        {
            lines.Add(Text("Panel.Gamepad.DriverOption"));
        }

        if (problems.HasFlag(VirtualGamepadProblems.GamepadNotX360))
        {
            lines.Add(Text("Panel.Gamepad.GamepadOption"));
        }

        lines.Add(Text("Panel.Gamepad.Untouched"));
        return string.Join('\n', lines);
    }

    private bool ProfileUsesFps(string? profileId)
    {
        var profile = FindProfile(_host.Settings.Current, profileId);
        return profile is not null && profile.Display.FpsLimit.Mode != ProfileValueMode.Leave;
    }

    private string Text(string key) => TryFindResource(key) as string ?? key;

    /// <summary>The message of <paramref name="key"/> with the cause in plain words; the
    /// exception itself goes to the log only.</summary>
    private string Failed(string key, Exception error)
    {
        _host.Log(DiagnosticLevel.Warning, "ui", $"{key}: {error.GetType().Name}: {error.Message}");
        return string.Format(CultureInfo.CurrentCulture, Text(key), Text(FailureCause.Key(error)));
    }

    /// <summary>Empty when there is no value, so an idle dashboard shows no "Device: ".</summary>
    private string Formatted(string key, string? value) =>
        string.IsNullOrEmpty(value)
            ? string.Empty
            : string.Format(CultureInfo.CurrentCulture, Text(key), value);
}

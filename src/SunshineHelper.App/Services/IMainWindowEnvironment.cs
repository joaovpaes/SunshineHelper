using System.Diagnostics;
using System.IO;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Domain.Launcher;
using SunshineHelper.Domain.Transitions;
using SunshineHelper.Infrastructure.CloseGame;
using SunshineHelper.Infrastructure.Diagnostics;
using SunshineHelper.Infrastructure.Launcher;
using SunshineHelper.Infrastructure.Playnite;
using SunshineHelper.Infrastructure.Startup;

namespace SunshineHelper.App.Services;

/// <summary>
/// What the main window reads from the PC itself, apart from the settings (E37a, ADR 0048): the Windows startup
/// entry, the administrator permission to close games, Playnite's folders and whether RTSS runs. The real window gets
/// <see cref="WindowsMainWindowEnvironment"/>; the UI tests give it fixed answers, so a screen is drawn the same on
/// every machine and nothing of the PC is touched.
/// </summary>
internal interface IMainWindowEnvironment
{
    bool IsStartupEnabled();

    void EnableStartup(string exePath);

    void DisableStartup();

    Task<ElevatedCloseSetupState> GetElevatedCloseStateAsync(CancellationToken cancellationToken);

    Task<ElevatedCloseSetupResult> InstallElevatedCloseAsync(CancellationToken cancellationToken);

    Task<ElevatedCloseSetupResult> UninstallElevatedCloseAsync(CancellationToken cancellationToken);

    bool IsRtssRunning();

    /// <summary>The stores found on the PC, among the ones the app can open silently (E24d). Only reads.</summary>
    IReadOnlyCollection<CurtainLauncher> FindStores();

    /// <summary>Opens a web page in the user's browser.</summary>
    void OpenLink(Uri link);

    /// <summary>The version shown at the foot of the menu (fixed in the tests, so the pictures do not change per release).</summary>
    string AppVersion { get; }

    /// <summary>The last lines of the app's own log (app.log), or null when it cannot be read.</summary>
    IReadOnlyList<string>? ReadLogLines(int maxLines);

    /// <summary>Installs and removes the Playnite extension; its disk operations are part of the environment.</summary>
    PlayniteExtensionService Playnite { get; }

    /// <summary>Where Playnite's data folder is looked for when none was chosen.</summary>
    string AppDataFolder { get; }
}

/// <summary>The real answers: the registry, the Task Scheduler, the process list and the disk.</summary>
internal sealed class WindowsMainWindowEnvironment : IMainWindowEnvironment
{
    private readonly WindowsStartupRegistration _startup = new();
    private readonly WindowsElevatedCloseSetup _elevatedClose = new();
    private readonly WindowsLauncherPrograms _stores = new();

    public PlayniteExtensionService Playnite { get; } = new(
        new FilePlayniteFiles(),
        Path.Combine(AppContext.BaseDirectory, "playnite-extension", PlayniteExtensionService.FolderName));

    public string AppVersion => AppHost.AppVersion;

    public string AppDataFolder => Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

    public bool IsStartupEnabled() => _startup.IsEnabled();

    public void EnableStartup(string exePath) => _startup.Enable(exePath);

    public void DisableStartup() => _startup.Disable();

    public Task<ElevatedCloseSetupState> GetElevatedCloseStateAsync(CancellationToken cancellationToken) =>
        _elevatedClose.GetStateAsync(cancellationToken);

    public Task<ElevatedCloseSetupResult> InstallElevatedCloseAsync(CancellationToken cancellationToken) =>
        _elevatedClose.InstallAsync(cancellationToken);

    public Task<ElevatedCloseSetupResult> UninstallElevatedCloseAsync(CancellationToken cancellationToken) =>
        _elevatedClose.UninstallAsync(cancellationToken);

    public IReadOnlyList<string>? ReadLogLines(int maxLines) =>
        DiagnosticFiles.ReadLastLines(FileDiagnosticLog.DefaultPath, maxLines);

    public void OpenLink(Uri link) =>
        Process.Start(new ProcessStartInfo(link.AbsoluteUri) { UseShellExecute = true })?.Dispose();

    public IReadOnlyCollection<CurtainLauncher> FindStores() =>
        [.. LauncherCatalog.All.Select(entry => entry.Launcher).Where(launcher => _stores.PathOf(launcher) is not null)];

    public bool IsRtssRunning()
    {
        var processes = Process.GetProcessesByName("RTSS");
        try
        {
            return processes.Length > 0;
        }
        finally
        {
            foreach (var process in processes)
            {
                process.Dispose();
            }
        }
    }
}

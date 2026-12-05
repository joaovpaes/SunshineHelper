using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Settings;
using SunshineHelper.Domain.Diagnostics;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Infrastructure.Controller;
using SunshineHelper.Infrastructure.Diagnostics;
using SunshineHelper.Infrastructure.Session;
using SunshineHelper.Infrastructure.Settings;

namespace SunshineHelper.App.Services;

/// <summary>A package written to disk and what was hidden in it.</summary>
internal sealed record CreatedPackage(string Path, HiddenCounts Hidden);

/// <summary>
/// Collects and writes a v2 diagnostic package (ADR 0038), the same way for every trigger
/// (<c>--diagnose</c> and the Log screen). Read-only on the PC; it only writes the package.
/// </summary>
internal static class DiagnosticPackageCreator
{
    /// <summary>
    /// <paramref name="hours"/> null means the last session. <paramref name="trigger"/> goes into
    /// the package's reason. Disk errors while writing are thrown to the caller.
    /// </summary>
    public static async Task<CreatedPackage> CreateAsync(int? hours, string trigger, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.Now;
        var choice = LastSessionWindow.Choose(
            hours,
            LastSessionWindow.Find(AppLogSource.ReadEntries(FileDiagnosticLog.DefaultPath)),
            now.LocalDateTime);
        var window = choice.Window;
        var settings = await ReadSettingsAsync(cancellationToken).ConfigureAwait(false);
        string? playnite = settings?.Playnite?.Folder;
        var collector = new DiagnosticPackageCollector(
        [
            new AppLogSource(FileDiagnosticLog.DefaultPath),
            new StateSource(FileSessionSnapshotStore.DefaultPath(), AppHost.PausedGamePath),

            // Before the other programs: their environment lines are the first to be cut.
            new SystemSource(new WindowsSystemFactsReader(), new XInputGamepadReader(), InstalledVersions.Read(settings?.SunshineLogPath), Environment.ProcessId),
            new SunshineSource(settings?.SunshineLogPath),
            new PlayniteSource(playnite ?? InstalledPlayniteData(), PlayniteProgramFolders(playnite)),
            new WindowsEventSource(new WindowsEventLogReader()),
        ]);

        string text = DiagnosticPackageBuilder.Build(new DiagnosticPackageInput
        {
            GeneratedAt = now,
            AppVersion = AppHost.AppVersion,
            OsVersion = Environment.OSVersion.Version.ToString(),
            Window = window,
            Reason = trigger + " (" + choice.Description + ")",
            Sources = await collector.CollectAsync(window, cancellationToken).ConfigureAwait(false),
            MachineName = Environment.MachineName,
            UserName = Environment.UserName,
        });

        string path = DiagnosticPackageFiles.Write(DiagnosticPackageFiles.DefaultFolder, now, text);
        return new CreatedPackage(path, LogRedactor.CountHidden(text));
    }

    /// <summary>settings.json; null when unreadable.</summary>
    private static async Task<AppSettings?> ReadSettingsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var loaded = await new SettingsService(new FileSettingsFileStore())
                .ReadAsync(AppHost.SettingsPath, cancellationToken).ConfigureAwait(false);
            return loaded.Settings;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string InstalledPlayniteData() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Playnite");

    // Portable: the program sits with the data. Installed: in the local application data.
    private static List<string> PlayniteProgramFolders(string? chosen)
    {
        string installed = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Playnite");
        return chosen is null ? [installed] : [chosen, installed];
    }
}

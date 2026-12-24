using System.IO;
using System.Reflection;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Settings;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Infrastructure.Diagnostics;
using SunshineHelper.Infrastructure.Session;

namespace SunshineHelper.App.Services;

/// <summary>What the app keeps on disk: where each file is, saving the settings, and the text of the report.</summary>
internal sealed partial class AppHost
{
    /// <summary>Three numbers on purpose: the fourth one made "1.0.0.0" look like an IP
    /// address to the redactor.</summary>
    public static string AppVersion { get; } = ReadVersion();

    /// <summary>The informational version keeps the "-preview.2" suffix that the numeric
    /// assembly version drops; the "+commit" build metadata the SDK appends is cut off.</summary>
    private static string ReadVersion()
    {
        var assembly = typeof(AppHost).Assembly;
        string? informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
        {
            int plus = informational.IndexOf('+', StringComparison.Ordinal);
            return plus >= 0 ? informational[..plus] : informational;
        }

        return assembly.GetName().Version?.ToString(3) ?? "unknown";
    }

    public static string SettingsPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SunshineHelper",
        "settings.json");

    /// <summary>Where the record of a paused game lives (next to the session snapshot).</summary>
    public static string PausedGamePath { get; } = Path.Combine(
        Path.GetDirectoryName(FileSessionSnapshotStore.DefaultPath()) ?? string.Empty,
        "paused.json");

    public static string DevicesPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SunshineHelper",
        "devices.json");

    /// <summary>The settings file this host reads and saves: the user's own, or a test folder's.</summary>
    public string SettingsFile { get; private init; } = SettingsPath;

    /// <summary>
    /// Saves a settings change to settings.json and puts it into use: the pipe handler and
    /// the log monitor read the new values from then on, and the log reader is restarted
    /// when its path changed. Serialized, so two quick edits never interleave. Throws
    /// <see cref="IOException"/> / <see cref="UnauthorizedAccessException"/> when the file
    /// cannot be written (nothing is applied then) and
    /// <see cref="InvalidOperationException"/> when the result would be invalid.
    /// </summary>
    public async Task UpdateSettingsAsync(Func<AppSettings, AppSettings> change, CancellationToken cancellationToken)
    {
        await _updateGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var previous = Settings.Current;
            var updated = change(previous);

            var validation = SettingsValidator.Validate(updated);
            if (!validation.IsValid)
            {
                throw new SettingsRejectedException(string.Join(' ', validation.Errors));
            }

            // Saved before it is used: a failed write must not leave the app running with
            // settings that the next start would not find.
            await _settingsService.SaveAsync(SettingsFile, updated, cancellationToken).ConfigureAwait(false);
            Settings.Publish(updated);

            if (!string.Equals(previous.SunshineLogPath, updated.SunshineLogPath, StringComparison.Ordinal))
            {
                await StopLogMonitorAsync().ConfigureAwait(false);
                StartLogMonitor();
            }
        }
        finally
        {
            _updateGate.Release();
        }
    }

    /// <summary>
    /// Builds the text of a diagnostic report from what is on disk right now (settings.json,
    /// app.log, the Sunshine log) and the description the user typed. Already redacted; it
    /// only returns the text, writing it to a file is the caller's job.
    /// </summary>
    public string BuildDiagnosticReport(string? description)
    {
        string? sunshineLogPath = Settings.Current.SunshineLogPath;
        return DiagnosticReportBuilder.Build(new DiagnosticReportInput
        {
            GeneratedAt = DateTimeOffset.Now,
            AppVersion = AppVersion,
            OsVersion = Environment.OSVersion.Version.ToString(),
            Description = description,
            SettingsJson = DiagnosticFiles.ReadText(SettingsFile),
            StartupProblems = StartupProblems,
            AppLogLines = DiagnosticFiles.ReadLastLines(FileDiagnosticLog.DefaultPath, DiagnosticReportBuilder.AppLogLineLimit),
            SunshineLogPath = sunshineLogPath,
            SunshineLogLines = string.IsNullOrWhiteSpace(sunshineLogPath)
                ? null
                : DiagnosticFiles.ReadLastLines(sunshineLogPath, DiagnosticReportBuilder.SunshineLogLineLimit),
        });
    }
}

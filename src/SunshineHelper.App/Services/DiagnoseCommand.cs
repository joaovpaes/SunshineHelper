using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Settings;
using SunshineHelper.Infrastructure.Diagnostics;
using SunshineHelper.Infrastructure.Settings;

namespace SunshineHelper.App.Services;

/// <summary>
/// <c>SunshineHelper.exe --diagnose [--horas N]</c> (ADR 0038, T9): writes a v2 diagnostic
/// package of the last N hours to <c>%LOCALAPPDATA%\SunshineHelper\diagnosticos</c>, prints its
/// path on the standard output (seen when the caller redirects it, e.g. <c>| Out-String</c>)
/// and exits. Read-only: it opens no window, starts no pipe and changes nothing on the PC,
/// so it also works while the app is running.
/// </summary>
internal static class DiagnoseCommand
{
    public const int ExitOk = 0;
    public const int ExitBadArguments = 2;
    public const int ExitWriteFailed = 3;

    public static async Task<int> RunAsync(IReadOnlyList<string> args, CancellationToken cancellationToken)
    {
        var request = DiagnoseRequest.Parse(args, out string? error);
        if (request is null)
        {
            await Console.Error.WriteLineAsync(error).ConfigureAwait(false);
            return ExitBadArguments;
        }

        var now = DateTimeOffset.Now;
        var window = new DiagnosticWindow(now.LocalDateTime.AddHours(-request.Hours), now.LocalDateTime);
        var collector = new DiagnosticPackageCollector(
            [new AppLogSource(FileDiagnosticLog.DefaultPath), new SunshineSource(await ReadSunshineLogPathAsync(cancellationToken).ConfigureAwait(false))]);

        string text = DiagnosticPackageBuilder.Build(new DiagnosticPackageInput
        {
            GeneratedAt = now,
            AppVersion = AppHost.AppVersion,
            OsVersion = Environment.OSVersion.Version.ToString(),
            Window = window,
            Reason = "--diagnose --horas " + request.Hours.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Sources = await collector.CollectAsync(window, cancellationToken).ConfigureAwait(false),
            MachineName = Environment.MachineName,
            UserName = Environment.UserName,
        });

        try
        {
            string path = DiagnosticPackageFiles.Write(DiagnosticPackageFiles.DefaultFolder, now, text);
            await Console.Out.WriteLineAsync(path).ConfigureAwait(false);
            return ExitOk;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await Console.Error.WriteLineAsync("could not write the package: " + ex.GetType().Name).ConfigureAwait(false);
            return ExitWriteFailed;
        }
    }

    /// <summary>The Sunshine log path from settings.json; null when unset or unreadable.</summary>
    private static async Task<string?> ReadSunshineLogPathAsync(CancellationToken cancellationToken)
    {
        try
        {
            var loaded = await new SettingsService(new FileSettingsFileStore())
                .ReadAsync(AppHost.SettingsPath, cancellationToken).ConfigureAwait(false);
            return loaded.Settings.SunshineLogPath;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}

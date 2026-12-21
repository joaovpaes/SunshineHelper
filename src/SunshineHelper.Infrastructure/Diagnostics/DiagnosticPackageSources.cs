using System.Text;
using System.Text.Json;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Gamepad;

namespace SunshineHelper.Infrastructure.Diagnostics;

/// <summary>The app's own log: <c>app.log</c> and the rotated <c>app.log.1</c>, oldest first.</summary>
public sealed class AppLogSource(string logPath) : IDiagnosticSource
{
    private const int MaxLinesPerFile = 50_000;

    public string Name => "app";

    public Task<DiagnosticSourceResult> CollectAsync(DiagnosticWindow window, CancellationToken cancellationToken)
    {
        var (lines, found) = ReadLines(logPath);
        List<string> warnings = found ? [] : ["app.log is missing or unreadable"];

        var entries = InWindow(lines, DiagnosticLogParsers.ParseAppLine, window);
        return Task.FromResult(new DiagnosticSourceResult(Name)
        {
            Entries = entries,
            State = DiagnosticState.FocusLines(entries),
            Warnings = warnings,
        });
    }

    /// <summary>Every line of the app's logs, whatever its time (to find the last session).</summary>
    public static IReadOnlyList<DiagnosticEntry> ReadEntries(string logPath) =>
        [.. ReadLines(logPath).Lines.Select(DiagnosticLogParsers.ParseAppLine).OfType<DiagnosticEntry>()];

    private static (IEnumerable<string> Lines, bool Found) ReadLines(string logPath)
    {
        var older = DiagnosticFiles.ReadLastLines(logPath + ".1", MaxLinesPerFile) ?? [];
        var current = DiagnosticFiles.ReadLastLines(logPath, MaxLinesPerFile);
        return (older.Concat(current ?? []), current is not null);
    }

    internal static List<DiagnosticEntry> InWindow(IEnumerable<string> lines, Func<string, DiagnosticEntry?> parse, DiagnosticWindow window) =>
        [.. lines.Select(parse).OfType<DiagnosticEntry>().Where(entry => window.Contains(entry.Time))];
}

/// <summary>
/// Sunshine: its log in the window, a few keys of <c>sunshine.conf</c> and the names and
/// commands of <c>apps.json</c>, from the folder of the log the user configured. Never
/// reads <c>sunshine_state.json</c> nor any credential (ADR 0038, P11). With
/// <paramref name="driverInstalled"/>, also the virtual controller check (ADR 0042, CT1).
/// </summary>
public sealed class SunshineSource(string? logPath, Func<bool?>? driverInstalled = null) : IDiagnosticSource
{
    public static readonly IReadOnlyList<string> ConfigKeys =
        ["min_log_level", "gamepad", "gamepad_driver", "global_prep_cmd", "dd_configuration_option"];

    private const int MaxLines = 50_000;
    private const int MaxApps = 20;

    public string Name => "sunshine";

    public Task<DiagnosticSourceResult> CollectAsync(DiagnosticWindow window, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(logPath))
        {
            return Task.FromResult(new DiagnosticSourceResult(Name) { Warnings = ["no Sunshine log path is set in the app"] });
        }

        List<string> warnings = [];
        var lines = DiagnosticFiles.ReadLastLines(logPath, MaxLines, DiagnosticFiles.MaxTailBytes * 4);
        if (lines is null)
        {
            warnings.Add("sunshine.log is missing or unreadable");
        }

        string folder = Path.GetDirectoryName(logPath) ?? string.Empty;
        string? conf = DiagnosticFiles.ReadText(Path.Combine(folder, "sunshine.conf"));
        List<string> environment = [.. ConfigLines(conf, warnings)];
        if (driverInstalled is not null)
        {
            environment.Add("virtual controller check: " + VirtualGamepadRule.Evaluate(conf, driverInstalled()).Describe());
        }

        environment.AddRange(AppLines(DiagnosticFiles.ReadText(Path.Combine(folder, "apps.json")), warnings));

        return Task.FromResult(new DiagnosticSourceResult(Name)
        {
            Entries = AppLogSource.InWindow(lines ?? [], DiagnosticLogParsers.ParseSunshineLine, window),
            Environment = environment,
            Warnings = warnings,
        });
    }

    /// <summary>Only the keys in <see cref="ConfigKeys"/>; one missing means Sunshine's default.</summary>
    public static IEnumerable<string> ConfigLines(string? conf, List<string> warnings)
    {
        ArgumentNullException.ThrowIfNull(warnings);
        if (conf is null)
        {
            warnings.Add("sunshine.conf not found next to the log");
            yield break;
        }

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string raw in conf.Split('\n'))
        {
            int equals = raw.IndexOf('=', StringComparison.Ordinal);
            if (equals > 0 && !raw.TrimStart().StartsWith('#'))
            {
                values[raw[..equals].Trim()] = raw[(equals + 1)..].Trim();
            }
        }

        foreach (string key in ConfigKeys)
        {
            yield return "sunshine.conf " + key + " = " + (values.TryGetValue(key, out string? value) ? value : "(default)");
        }
    }

    /// <summary>"name · cmd" of each app (no images, no environment, no ids).</summary>
    public static IEnumerable<string> AppLines(string? json, List<string> warnings)
    {
        ArgumentNullException.ThrowIfNull(warnings);
        if (json is null)
        {
            warnings.Add("apps.json not found next to the log");
            return [];
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("apps", out var apps) || apps.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            return [.. apps.EnumerateArray().Take(MaxApps).Select(app => "apps.json " + Text(app, "name") + " · " + Text(app, "cmd"))];
        }
        catch (JsonException)
        {
            warnings.Add("apps.json is not valid JSON");
            return [];
        }
    }

    private static string Text(JsonElement app, string property) =>
        app.ValueKind == JsonValueKind.Object && app.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? "-"
            : "-";
}

/// <summary>Where packages are saved: <c>%LOCALAPPDATA%\SunshineHelper\diagnosticos</c> (ADR 0044).</summary>
public static class DiagnosticPackageFiles
{
    public static string DefaultFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SunshineHelper",
        "diagnosticos");

    /// <summary>Writes <c>diagnostico-AAAAMMDD-HHMM.md</c> through a temporary file, so a
    /// half-written package never appears, and returns its path.</summary>
    public static string Write(string folder, DateTimeOffset now, string text)
    {
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, now.ToString("'diagnostico-'yyyyMMdd-HHmm'.md'", System.Globalization.CultureInfo.InvariantCulture));
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        File.Move(temporary, path, overwrite: true);
        return path;
    }
}

using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.Infrastructure.Diagnostics;

/// <summary>
/// Playnite: its two logs in the window (without debug lines, which would push everything else
/// out of the timeline), the version, the start mode, the themes and the extensions. Reads only
/// those keys of its settings and never its library (ADR 0038, P5, P11).
/// </summary>
/// <param name="dataFolder">Playnite's data folder; null when it was not found.</param>
/// <param name="programFolders">Where <c>Playnite.dll</c> may be, for the version.</param>
public sealed partial class PlayniteSource(string? dataFolder, IReadOnlyList<string> programFolders) : IDiagnosticSource
{
    private const int MaxLines = 50_000;
    private const int MaxExtensions = 40;

    public string Name => "playnite";

    public Task<DiagnosticSourceResult> CollectAsync(DiagnosticWindow window, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dataFolder) || !Directory.Exists(dataFolder))
        {
            return Task.FromResult(new DiagnosticSourceResult(Name) { Warnings = ["Playnite folder not found"] });
        }

        List<string> warnings = [];
        List<DiagnosticEntry> entries = [];
        foreach (string file in new[] { "playnite.log", "extensions.log" })
        {
            var lines = DiagnosticFiles.ReadLastLines(Path.Combine(dataFolder, file), MaxLines);
            if (lines is null)
            {
                warnings.Add(file + " is missing or unreadable");
                continue;
            }

            entries.AddRange(Parse(lines, window.To));
        }

        return Task.FromResult(new DiagnosticSourceResult(Name)
        {
            Entries = [.. entries.Where(entry => entry.Level != EntryLevel.Debug && window.Contains(entry.Time)).OrderBy(entry => entry.Time)],
            Environment = [.. EnvironmentLines(dataFolder)],
            Warnings = warnings,
        });
    }

    // A warning or error is often followed by the exception: its first line says what failed.
    private static IEnumerable<DiagnosticEntry> Parse(IReadOnlyList<string> lines, DateTime reference)
    {
        for (int i = 0; i < lines.Count; i++)
        {
            var entry = DiagnosticLogParsers.ParsePlayniteLine(lines[i], reference);
            if (entry is null)
            {
                continue;
            }

            if (entry.Level >= EntryLevel.Warning && i + 1 < lines.Count
                && DiagnosticLogParsers.ParsePlayniteLine(lines[i + 1], reference) is null)
            {
                entry = entry with { Message = entry.Message + " | " + lines[i + 1].Trim() };
            }

            yield return entry;
        }
    }

    private IEnumerable<string> EnvironmentLines(string folder)
    {
        string? program = programFolders.Select(candidate => Path.Combine(candidate, "Playnite.dll")).FirstOrDefault(File.Exists);
        if (program is not null)
        {
            // From Playnite.dll (the .exe says 1.0.0). Without four parts, which would look like
            // an IP address and be hidden.
            var version = FileVersionInfo.GetVersionInfo(program);
            yield return string.Create(CultureInfo.InvariantCulture, $"playnite version: {version.FileMajorPart}.{version.FileMinorPart}");
        }

        var (fullscreen, desktopTheme) = ReadConfig(Path.Combine(folder, "config.json"));
        var (_, fullscreenTheme) = ReadConfig(Path.Combine(folder, "fullscreenConfig.json"));
        string starts = fullscreen switch { true => "yes", false => "no", null => "-" };
        yield return "playnite starts in fullscreen: " + starts + " · desktop theme: " + desktopTheme + " · fullscreen theme: " + fullscreenTheme;

        List<string> extensions = [.. Extensions(Path.Combine(folder, "Extensions"))];
        yield return string.Create(CultureInfo.InvariantCulture, $"playnite extensions ({extensions.Count}): ")
            + string.Join(", ", extensions.Take(MaxExtensions));
    }

    private static (bool? Fullscreen, string Theme) ReadConfig(string path)
    {
        string? json = DiagnosticFiles.ReadText(path);
        if (json is null)
        {
            return (null, "-");
        }

        try
        {
            using var document = JsonDocument.Parse(json.TrimStart('\uFEFF'));
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return (null, "-");
            }

            bool? fullscreen = root.TryGetProperty("StartInFullscreen", out var start) && start.ValueKind is JsonValueKind.True or JsonValueKind.False
                ? start.GetBoolean()
                : null;
            string theme = root.TryGetProperty("Theme", out var value) && value.ValueKind == JsonValueKind.String
                ? ThemeId().Replace(value.GetString() ?? "-", string.Empty)
                : "-";
            return (fullscreen, theme);
        }
        catch (JsonException)
        {
            return (null, "-");
        }
    }

    private static List<string> Extensions(string folder)
    {
        try
        {
            return !Directory.Exists(folder)
                ? []
                : [.. Directory.GetDirectories(folder)
                    .Select(directory => DiagnosticFiles.ReadText(Path.Combine(directory, "extension.yaml")))
                    .OfType<string>()
                    .Select(yaml => (Value(yaml, "Name") + " " + Value(yaml, "Version")).Trim())
                    .Where(text => text.Length > 0)
                    .Order(StringComparer.OrdinalIgnoreCase)];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static string Value(string yaml, string key) =>
        yaml.Split('\n')
            .Where(line => line.StartsWith(key + ":", StringComparison.Ordinal))
            .Select(line => line[(key.Length + 1)..].Trim().Trim('"', '\''))
            .FirstOrDefault() ?? string.Empty;

    // The theme folder ends in its id ("Nova_X_0a95b7a3-..."): the name is enough.
    [GeneratedRegex(@"_[0-9a-fA-F]{8}(?:-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}$", RegexOptions.CultureInvariant)]
    private static partial Regex ThemeId();
}

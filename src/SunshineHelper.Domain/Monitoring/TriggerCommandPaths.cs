using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SunshineHelper.Domain.Monitoring;

/// <summary>
/// Finds where the Sunshine configuration says the Trigger is: the global prep commands in
/// <c>sunshine.conf</c> and the prep commands of each app in <c>apps.json</c>
/// (docs/adr/0061-auxiliar-elevado-separado-do-trigger.md, section 3). Only full paths with a
/// drive letter count: a bare or relative name cannot be checked, and guessing would raise
/// false alarms.
/// </summary>
public static partial class TriggerCommandPaths
{
    private const string GlobalKey = "global_prep_cmd";

    public static IReadOnlyList<string> Find(string? sunshineConf, string? appsJson)
    {
        List<string> commands = [];
        AddGlobalCommands(sunshineConf, commands);
        AddAppCommands(appsJson, commands);

        return [.. commands
            .SelectMany(command => TriggerPath().Matches(command).Select(match => match.Value))
            .Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    private static void AddGlobalCommands(string? conf, List<string> commands)
    {
        if (conf is null)
        {
            return;
        }

        var lines = conf.Split('\n');
        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index].TrimStart();
            int equals = line.IndexOf('=', StringComparison.Ordinal);
            if (equals < 0 || !line.AsSpan(0, equals).Trim().Equals(GlobalKey, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // The list may go on over the next lines: the reader takes one JSON value and
            // ignores whatever comes after it.
            string rest = string.Join('\n', lines[(index + 1)..].Prepend(line[(equals + 1)..]));
            try
            {
                var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(rest));
                using var document = JsonDocument.ParseValue(ref reader);
                AddPrepCommands(document.RootElement, commands);
            }
            catch (JsonException)
            {
                // Not a list we understand: nothing to check there.
            }
        }
    }

    private static void AddAppCommands(string? json, List<string> commands)
    {
        if (json is null)
        {
            return;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("apps", out var apps)
                || apps.ValueKind != JsonValueKind.Array)
            {
                return;
            }

            foreach (var app in apps.EnumerateArray())
            {
                if (app.ValueKind == JsonValueKind.Object && app.TryGetProperty("prep-cmd", out var prep))
                {
                    AddPrepCommands(prep, commands);
                }
            }
        }
        catch (JsonException)
        {
            // Sunshine may be rewriting the file; the next check reads it again.
        }
    }

    private static void AddPrepCommands(JsonElement list, List<string> commands)
    {
        if (list.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        foreach (var entry in list.EnumerateArray())
        {
            if (entry.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            foreach (string name in (string[])["do", "undo"])
            {
                if (entry.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
                {
                    commands.Add(value.GetString()!);
                }
            }
        }
    }

    // No colon after the drive's own, so a match always starts at the drive letter closest to
    // the name, even in "cmd /c C:\...\SunshineHelper.Trigger.exe" with or without quotes.
    [GeneratedRegex(
        @"(?<![A-Za-z])[A-Za-z]:[\\/][^""<>|?*:]*?(?<=[\\/])SunshineHelper\.Trigger\.exe(?![\w.])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TriggerPath();
}

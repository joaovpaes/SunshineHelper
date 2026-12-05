using System.Globalization;

namespace SunshineHelper.Application.Diagnostics;

/// <summary>One record of the Windows event logs, with the time in the PC's local time.</summary>
/// <param name="Message">The formatted text; empty when Windows could not format it.</param>
/// <param name="Data">The raw values of the event, which do not depend on the language.</param>
public sealed record WindowsEvent(
    DateTime Time,
    string Log,
    string Provider,
    int Id,
    EntryLevel Level,
    string Message,
    IReadOnlyList<string> Data);

public interface IWindowsEventReader
{
    /// <summary>The warnings and errors of a log in the window; null when it cannot be read.</summary>
    IReadOnlyList<WindowsEvent>? Read(string logName, DiagnosticWindow window);
}

/// <summary>Which events say something about streaming: the rest of Windows stays out.</summary>
public static class WindowsEventRules
{
    public const string ApplicationLog = "Application";
    public const string SystemLog = "System";

    private static readonly string[] _processes = ["sunshine", "playnite", "rtss"];
    private static readonly string[] _crashProviders = ["Application Error", "Application Hang", ".NET Runtime"];
    private static readonly string[] _videoDrivers = ["nvlddmkm", "amdkmdag", "amdwddmg", "igfx"];
    private const int DisplayDriverReset = 4101;

    public static bool IsRelevant(WindowsEvent found)
    {
        ArgumentNullException.ThrowIfNull(found);
        if (found.Log == ApplicationLog)
        {
            // The first value names the program that failed; further down are stack traces.
            string program = found.Data.Count == 0 ? string.Empty : found.Data[0].Split('\n')[0];
            return _crashProviders.Contains(found.Provider, StringComparer.OrdinalIgnoreCase) && NamesOurs(program);
        }

        return found.Provider switch
        {
            "Display" => found.Id == DisplayDriverReset,
            "Service Control Manager" => found.Data.Append(found.Message).Any(value => value.Contains("sunshine", StringComparison.OrdinalIgnoreCase)),
            _ => _videoDrivers.Contains(found.Provider, StringComparer.OrdinalIgnoreCase),
        };
    }

    public static DiagnosticEntry ToEntry(WindowsEvent found)
    {
        ArgumentNullException.ThrowIfNull(found);
        string text = string.IsNullOrWhiteSpace(found.Message) ? string.Join(" · ", found.Data) : found.Message;
        string oneLine = string.Join(' ', text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        return new DiagnosticEntry(
            found.Time,
            "windows",
            found.Level,
            found.Log.ToLowerInvariant(),
            string.Create(CultureInfo.InvariantCulture, $"{found.Provider} {found.Id}: {oneLine}"));
    }

    private static bool NamesOurs(string text) =>
        _processes.Any(name => text.Contains(name, StringComparison.OrdinalIgnoreCase));
}

/// <summary>Crashes of the streaming programs, display driver resets and Sunshine service
/// errors, from the Windows event logs (ADR 0038).</summary>
public sealed class WindowsEventSource(IWindowsEventReader reader) : IDiagnosticSource
{
    private static readonly string[] _logs = [WindowsEventRules.ApplicationLog, WindowsEventRules.SystemLog];

    public string Name => "windows";

    public Task<DiagnosticSourceResult> CollectAsync(DiagnosticWindow window, CancellationToken cancellationToken)
    {
        List<WindowsEvent> found = [];
        List<string> warnings = [];
        foreach (string log in _logs)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var events = reader.Read(log, window);
            if (events is null)
            {
                warnings.Add("the " + log + " event log could not be read");
                continue;
            }

            found.AddRange(events.Where(WindowsEventRules.IsRelevant));
        }

        return Task.FromResult(new DiagnosticSourceResult(Name)
        {
            // No event is good news, not a suspicious silence.
            HasLog = found.Count > 0,
            Entries = [.. found.OrderBy(item => item.Time).Select(WindowsEventRules.ToEntry)],
            Environment = [string.Create(CultureInfo.InvariantCulture, $"Windows event logs: {found.Count} relevant events in the window")],
            Warnings = warnings,
        });
    }
}

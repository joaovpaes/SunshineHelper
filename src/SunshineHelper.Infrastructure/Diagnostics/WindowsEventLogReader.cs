using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.Infrastructure.Diagnostics;

/// <summary>Reads the Windows event logs, which a normal user may do for Application and System.</summary>
public sealed class WindowsEventLogReader : IWindowsEventReader
{
    // Newest first, so a very noisy PC loses the oldest ones.
    private const int MaxEvents = 2_000;

    public IReadOnlyList<WindowsEvent>? Read(string logName, DiagnosticWindow window)
    {
        ArgumentNullException.ThrowIfNull(window);

        // Levels 1 to 3: critical, error and warning.
        string from = Utc(window.From);
        string to = Utc(window.To);
        string filter = string.Create(
            CultureInfo.InvariantCulture,
            $"*[System[(Level=1 or Level=2 or Level=3) and TimeCreated[@SystemTime>='{from}' and @SystemTime<='{to}']]]");

        try
        {
            using var reader = new EventLogReader(new EventLogQuery(logName, PathType.LogName, filter) { ReverseDirection = true });
            List<WindowsEvent> events = [];
            while (events.Count < MaxEvents)
            {
                using var record = reader.ReadEvent();
                if (record is null)
                {
                    break;
                }

                events.Add(Convert(logName, record));
            }

            return events;
        }
        catch (Exception ex) when (ex is EventLogException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string Utc(DateTime local) =>
        local.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

    private static WindowsEvent Convert(string logName, EventRecord record) =>
        new(
            record.TimeCreated ?? DateTime.MinValue,
            logName,
            record.ProviderName ?? string.Empty,
            record.Id,
            record.Level switch
            {
                1 or 2 => EntryLevel.Error,
                3 => EntryLevel.Warning,
                _ => EntryLevel.Info,
            },
            Description(record),
            [.. record.Properties.Select(property => System.Convert.ToString(property.Value, CultureInfo.InvariantCulture) ?? string.Empty)]);

    // The text lives in the program that logged it, which may be gone.
    private static string Description(EventRecord record)
    {
        try
        {
            return record.FormatDescription() ?? string.Empty;
        }
        catch (EventLogException)
        {
            return string.Empty;
        }
    }
}

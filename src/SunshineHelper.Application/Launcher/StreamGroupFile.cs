using System.Globalization;

namespace SunshineHelper.Application.Launcher;

/// <summary>The list the gate leaves for the app: the ids of the programs that hold the stream, one per line (addendum 13 of
/// docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md). Only ids: the app finds out by itself what each one is.</summary>
public static class StreamGroupFile
{
    public const string FileName = "stream-group.txt";

    public static string DefaultPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SunshineHelper", FileName);

    public static string Format(IReadOnlyList<int> ids) => string.Join('\n', ids.Select(id => id.ToString(CultureInfo.InvariantCulture)));

    /// <summary>Lines that are not an id are skipped.</summary>
    public static IReadOnlyList<int> Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        List<int> ids = [];
        foreach (string line in text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (int.TryParse(line, NumberStyles.None, CultureInfo.InvariantCulture, out int id) && id > 0)
            {
                ids.Add(id);
            }
        }

        return ids;
    }
}

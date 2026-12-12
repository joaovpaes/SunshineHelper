using System;
using System.Globalization;
using System.Text;

namespace SunshineHelper.PlayniteBridge;

/// <summary>
/// The text of <c>playnite-game.json</c>, the record SunshineHelper reads when a game starts
/// (docs/adr/0022-nome-do-jogo-pela-extensao-do-playnite.md, docs/adr/0035-extensao-do-playnite-em-csharp.md).
/// Same fields and schema as the old PowerShell script, so the app reads it unchanged. Written by hand: Playnite 10
/// runs on .NET Framework 4.6.2, which has no JSON writer of its own, and the extension takes no other library.
/// </summary>
internal static class GameRecordJson
{
    /// <summary>The schema the app understands (<c>PlayniteGameRecord.TryParse</c>).</summary>
    public const int SchemaVersion = 1;

    public static string Write(string name, int processId, string installDirectory, string source, DateTime startedAtUtc)
    {
        var json = new StringBuilder(256);
        json.Append("{\"schemaVersion\":").Append(SchemaVersion.ToString(CultureInfo.InvariantCulture));
        json.Append(",\"name\":");
        AppendString(json, name);
        json.Append(",\"processId\":").Append(Math.Max(processId, 0).ToString(CultureInfo.InvariantCulture));
        json.Append(",\"installDirectory\":");
        AppendString(json, installDirectory);
        json.Append(",\"source\":");
        AppendString(json, source);
        json.Append(",\"startedAt\":");
        AppendString(json, startedAtUtc.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture));
        json.Append('}');
        return json.ToString();
    }

    private static void AppendString(StringBuilder json, string value)
    {
        json.Append('"');
        foreach (char c in value)
        {
            switch (c)
            {
                case '"':
                    json.Append("\\\"");
                    break;
                case '\\':
                    json.Append("\\\\");
                    break;
                default:
                    if (c < ' ')
                    {
                        json.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        json.Append(c);
                    }

                    break;
            }
        }

        json.Append('"');
    }
}

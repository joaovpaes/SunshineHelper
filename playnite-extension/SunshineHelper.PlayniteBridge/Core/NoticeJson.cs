using System;
using System.Globalization;
using System.Text;

namespace SunshineHelper.PlayniteBridge;

/// <summary>
/// The text of <c>playnite-event.json</c> (E12b, docs/adr/0035-extensao-do-playnite-em-csharp.md): the last notice the
/// extension gave, one of <c>starting</c> (Play was clicked, before Playnite leaves the screen), <c>cancelled</c> (the
/// start did not happen) and <c>stopped</c> (the game ended). A separate file, so <c>playnite-game.json</c> keeps its
/// meaning: it exists only while a game runs.
/// </summary>
internal static class NoticeJson
{
    public const int SchemaVersion = 1;

    public const string Starting = "starting";
    public const string Cancelled = "cancelled";
    public const string Stopped = "stopped";

    public static string Write(string kind, string name, string installDirectory, string source, string coverPath, DateTime atUtc)
    {
        var json = new StringBuilder(256);
        json.Append("{\"schemaVersion\":").Append(SchemaVersion.ToString(CultureInfo.InvariantCulture));
        json.Append(",\"event\":");
        GameRecordJson.AppendString(json, kind);
        json.Append(",\"name\":");
        GameRecordJson.AppendString(json, name);
        json.Append(",\"installDirectory\":");
        GameRecordJson.AppendString(json, installDirectory);
        json.Append(",\"source\":");
        GameRecordJson.AppendString(json, source);
        json.Append(",\"coverPath\":");
        GameRecordJson.AppendString(json, coverPath);
        json.Append(",\"at\":");
        GameRecordJson.AppendString(json, atUtc.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture));
        json.Append('}');
        return json.ToString();
    }
}

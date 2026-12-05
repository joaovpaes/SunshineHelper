using System.Globalization;
using SunshineHelper.Application.Pause;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;

namespace SunshineHelper.Application.Diagnostics;

/// <summary>Turns the app's state files into the lines of the State section (ADR 0038).</summary>
public static class DiagnosticState
{
    /// <summary>From <c>current-session.json</c>; null when the file does not exist.</summary>
    public static IReadOnlyList<string> SnapshotLines(string? json)
    {
        if (json is null)
        {
            return ["session: nothing pending (no current-session.json)"];
        }

        try
        {
            var snapshot = SessionSnapshotSerializer.Deserialize(json);
            return
            [
                string.Create(CultureInfo.InvariantCulture, $"session: pending, {snapshot.State}, captured {snapshot.CapturedAt:yyyy-MM-dd HH:mm:ss zzz}, profile {snapshot.ProfileId ?? "-"}, device {snapshot.ClientName ?? "-"}"),
                .. snapshot.Modules.OrderBy(module => module.Order).Select(module =>
                    string.Create(CultureInfo.InvariantCulture, $"session module {module.ModuleId}: {module.ApplyState}{(module.SurvivesReboot ? ", survives a reboot" : string.Empty)}")),
            ];
        }
        catch (SnapshotFormatException)
        {
            return ["session: current-session.json exists but is not readable by this version"];
        }
    }

    /// <summary>From <c>paused.json</c>; null when the file does not exist.</summary>
    public static IReadOnlyList<string> PausedLines(string? json)
    {
        if (json is null)
        {
            return ["pause: no frozen game (no paused.json)"];
        }

        var game = PausedGameSerializer.TryDeserialize(json);
        return game is null
            ? ["pause: paused.json exists but is not valid"]
            : [string.Create(CultureInfo.InvariantCulture, $"pause: {game.Name} (PID {game.ProcessId}) frozen since {game.PausedAt:yyyy-MM-dd HH:mm:ss zzz}{(game.Elevated ? ", as administrator" : string.Empty)}")];
    }
}
